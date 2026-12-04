using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;
using Glasswork.Glass;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.Windows.Windows;

namespace Glasswork.Backend;

/// <summary>
/// Records glass into ImGui draw lists as draw callbacks. Dalamud runs them mid render pass with the back buffer
/// bound, so the glass refracts everything drawn before it, other windows included. Where glass cannot run (device
/// not ready, a popped-out viewport, a fault, a suspended layer, the Flat quality) a translucent fill stands in.
/// </summary>
/// <remarks>
/// Every member runs on the draw thread. Per-frame request records live in native memory the callbacks read, so
/// nothing is allocated once the arenas are warm. Dispose the layer after unsubscribing from the host's draw event:
/// a callback recorded in a draw list must never outlive the memory and the code it points at.
/// </remarks>
public sealed unsafe partial class GlassLayer : IDisposable
{
    private const int RequestChunkCapacity = 64;
    private const int GroupChunkCapacity = 16;
    private const float MaxDeltaSeconds = 0.1f;
    private const int MinBlurLevels = 1;
    private const int MaxBlurLevels = 4;
    private const int MaxCoveredRects = 8;

    private readonly Func<nint> deviceHandle;
    private readonly Action<string, Exception?>? log;
    private readonly NativeArena<GlassRequest> requests = new(RequestChunkCapacity);
    private readonly NativeArena<GlassGroup> groups = new(GroupChunkCapacity);
    private readonly WindowCover windowCover = new();
    private readonly GlassLayerState* state;
    private GCHandle selfHandle;
    private BackdropCapture?[] groupCaptures = new BackdropCapture?[GroupChunkCapacity];
    private ID3D11Device* device;
    private ID3D11DeviceContext* context;
    private GlassRenderer? renderer;
    private GpuTimer? timer;
    private QualityLadder ladder;
    private PointerLeanState pointer;
    private GlassGroup* currentGroup;
    private GlassGroup* sharedRun;
    private int groupDepth;
    private int frame;
    private int recordedThisFrame;
    private int capturesThisFrame;
    private int suspendDepth;
    private bool faulted;
    private bool disposed;
    private bool multisampledTarget;

    /// <summary>Creates the layer.</summary>
    /// <param name="deviceHandle">Returns the host's Direct3D 11 device as an IUnknown pointer, or 0 while it is not ready.</param>
    /// <param name="log">Receives messages and the exception that turned glass off, if any.</param>
    public GlassLayer(Func<nint> deviceHandle, Action<string, Exception?>? log = null)
    {
        ArgumentNullException.ThrowIfNull(deviceHandle);
        this.deviceHandle = deviceHandle;
        this.log = log;
        selfHandle = GCHandle.Alloc(this, GCHandleType.Normal);
        state = (GlassLayerState*)NativeMemory.AllocZeroed((nuint)sizeof(GlassLayerState));
        state->LayerHandle = GCHandle.ToIntPtr(selfHandle);
    }

    /// <summary>True once the renderer exists and has not faulted.</summary>
    public bool Ready => renderer != null && !faulted;

    /// <summary>True after a callback threw; glass stays off for the session and fallbacks draw.</summary>
    public bool Faulted => faulted;

    /// <summary>True while at least one <see cref="Suspend"/> scope is open: every shape then takes the fallback fill, because a draw list's vertices will be moved after recording.</summary>
    public bool Suspended => suspendDepth > 0;

    /// <summary>The ceiling of the quality ladder.</summary>
    public GlassQuality MaxQuality { get; set; } = GlassQuality.Full;

    /// <summary>The rung the glass draws at this frame: the ceiling, or a step below it while the GPU budget is exceeded.</summary>
    public GlassQuality Quality => ladder.Quality;

    /// <summary>GPU milliseconds per frame the ladder allows before it steps down a rung; 0.5 by default. <see cref="double.PositiveInfinity"/> pins the ceiling, for deterministic renders and benchmarks.</summary>
    public double BudgetMilliseconds
    {
        get => ladder.EffectiveBudget;
        set => ladder.Budget = value;
    }

    /// <summary>Whether the highlight leans toward the mouse while it is near a shape. The lean eases after the pointer and settles exactly on it once it rests, so a still pointer leaves the material bit-identical frame to frame.</summary>
    public bool PointerLight { get; set; } = true;

    /// <summary>Set from the user's reduced motion setting: the light then stays where the material puts it.</summary>
    public bool ReducedMotion { get; set; }

    /// <summary>
    /// On by default: inside a group, glass drawn after content was painted (the draw list gained vertices since the
    /// previous member, or it is another draw list) takes a fresh capture first, as <see cref="Regroup"/> would, so
    /// members after content see the group's earlier glass, which is on screen by then. Off, members share one
    /// capture strictly and calling <see cref="Regroup"/> where content was painted is the author's job.
    /// </summary>
    public bool AutoRegroup { get; set; } = true;

    /// <summary>
    /// On by default: consecutive glass draws outside a group, in the same draw list and with the same blur, share one
    /// backdrop capture as long as nothing painted since that capture (content drawn in between, or the earlier draws'
    /// own glass) reaches the next draw's sampling region, and the shared region costs no more than separate ones. The
    /// shared capture then holds exactly what each draw would have sampled, so the pixels do not change; only the
    /// captures do. A <see cref="GlassMaterial.Layered"/> material always takes its own. Off, every draw outside a group
    /// takes its own capture.
    /// <para>
    /// At the <see cref="GlassQuality.Reduced"/> rung the run goes further, as a group does: glass in one window shares
    /// the capture even where it lies over the run's earlier glass, which it then no longer sees (a card over the window
    /// body samples the backdrop behind the window, as glass in a group does). When the capture is taken, the window's
    /// commands after it are read in the order they render, and glass with content painted under its shape since then
    /// (more than three pixels in from its edge, and at a quarter opacity or more) takes its own capture instead, so no
    /// content vanishes beneath glass. Layered glass keeps its own capture and leaves the run open. Where a later member
    /// of a run or a group composites its interior at full opacity from the same capture, the members before it leave
    /// that part of their interior out, since it would be replaced whole.
    /// </para>
    /// </summary>
    public bool ShareCaptures { get; set; } = true;

    /// <summary>GPU milliseconds the glass took in the most recent measured frame.</summary>
    public double GpuMilliseconds { get; private set; }

    /// <summary>How many glass draws that frame ran.</summary>
    public int GpuDraws { get; private set; }

    /// <summary>How many backdrop captures the layer's callbacks took in the previous frame: one per group, shared by its members, one per run of draws that share a capture under <see cref="ShareCaptures"/>, and one per other glass draw; a frozen backdrop (<see cref="BeginFrozen"/>) that composites from its kept capture counts none. A capture copies and blurs the screen behind the glass, so this is the number grouping and sharing bring down.</summary>
    public int LastFrameCaptures { get; private set; }

    /// <summary>Call first thing every frame, before any glass is drawn.</summary>
    public void BeginFrame()
    {
        if (disposed)
        {
            return;
        }

        frame++;
        recordedThisFrame = 0;
        LastFrameCaptures = capturesThisFrame;
        capturesThisFrame = 0;
        state->RanThisFrame = 0;
        requests.Reset();
        groups.Reset();
        currentGroup = null;
        sharedRun = null;
        groupDepth = 0;
        EndTiltCapture();
        try
        {
            AdvanceFrozen();
            ReleaseGroupCaptures();
            if (renderer == null && !faulted)
            {
                TryCreateRenderer();
            }

            EnsureNoise();
            EnsureWinter();
            ReadTimer();
        }
        catch (Exception exception)
        {
            Fault(exception);
        }

        ladder.Advance(MaxQuality, GpuMilliseconds, GpuDraws);
        AdvancePointer();
    }

    /// <summary>Opens a group: glass until <see cref="EndGroup"/> shares one capture and does not see other glass in the group. Nested groups join the outer one.</summary>
    public void BeginGroup()
    {
        if (disposed)
        {
            return;
        }

        groupDepth++;
        if (groupDepth == 1)
        {
            sharedRun = null;
            OpenGroup();
        }
    }

    /// <summary>Closes the current group.</summary>
    public void EndGroup()
    {
        if (disposed || groupDepth == 0)
        {
            return;
        }

        groupDepth--;
        if (groupDepth == 0)
        {
            currentGroup = null;
        }
    }

    /// <summary>Inside a group: glass from here on takes a fresh capture, because content was painted since the group's capture.</summary>
    public void Regroup()
    {
        if (disposed || groupDepth == 0)
        {
            return;
        }

        OpenGroup();
    }

    /// <summary>A group for a using block.</summary>
    public GlassGroupScope Group()
    {
        BeginGroup();
        return new GlassGroupScope(this);
    }

    /// <summary>Suspends glass for a using block: shapes drawn inside take the fallback fill. Scopes nest freely, each disposal counts one down, and an exception inside still ends the scope.</summary>
    public GlassSuspendScope Suspend()
    {
        suspendDepth++;
        return new GlassSuspendScope(this, suspendDepth);
    }

    internal void EndSuspend(int depth)
    {
        if (suspendDepth >= depth)
        {
            suspendDepth = depth - 1;
        }
    }

    /// <summary>True when a draw now would record glass: the renderer is ready and not faulted, the layer is not suspended, the target is not multisampled, the quality is above <see cref="GlassQuality.Flat"/> and the current window sits on the main viewport.</summary>
    public bool CanRecord() => CanRecordNow(out _);

    /// <summary>Records glass for up to <see cref="GlassMaterial.MaxShapes"/> shapes, which merge when the material's merge smoothness is above zero, or draws the fallback fill where glass cannot run.</summary>
    /// <returns>True when glass was recorded; false when the fallback fill drew or nothing was visible.</returns>
    public bool Draw(ImDrawListPtr drawList, ReadOnlySpan<GlassShape> shapes, in GlassMaterial material) => Record(drawList, shapes, in material, true);

    /// <summary>Records glass for one shape, or draws the fallback fill where glass cannot run.</summary>
    /// <returns>True when glass was recorded; false when the fallback fill drew or nothing was visible.</returns>
    public bool Draw(ImDrawListPtr drawList, in GlassShape shape, in GlassMaterial material)
    {
        ReadOnlySpan<GlassShape> shapes = [shape];
        return Record(drawList, shapes, in material, true);
    }

    /// <summary>Records glass for up to <see cref="GlassMaterial.MaxShapes"/> shapes or draws nothing at all, for hosts with a fallback of their own.</summary>
    /// <returns>True when glass was recorded; false when nothing was drawn.</returns>
    public bool TryDraw(ImDrawListPtr drawList, ReadOnlySpan<GlassShape> shapes, in GlassMaterial material) => Record(drawList, shapes, in material, false);

    /// <summary>Records glass for one shape or draws nothing at all, for hosts with a fallback of their own.</summary>
    /// <returns>True when glass was recorded; false when nothing was drawn.</returns>
    public bool TryDraw(ImDrawListPtr drawList, in GlassShape shape, in GlassMaterial material)
    {
        ReadOnlySpan<GlassShape> shapes = [shape];
        return Record(drawList, shapes, in material, false);
    }

    /// <summary>Drops the pooled textures (on a buffer resize or device loss) and keeps the renderer.</summary>
    public void ReleaseResources()
    {
        if (disposed)
        {
            return;
        }

        try
        {
            ForgetFrozen();
            ReleaseGroupCaptures();
            renderer?.ReleasePool();
            ReleaseNoise();
            ReleaseWinter();
        }
        catch (Exception exception)
        {
            Fault(exception);
        }

        multisampledTarget = false;
    }

    /// <summary>
    /// Frees the renderer, the timer and the request memory. Unsubscribe from the host's draw event first. When a
    /// callback recorded this frame has not run yet, the request memory is kept so that callback returns harmlessly.
    /// </summary>
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        var callbacksPending = state->RanThisFrame < recordedThisFrame;
        state->Disposed = 1;
        try
        {
            renderer?.EndAllCaptures();
        }
        catch (Exception exception)
        {
            log?.Invoke("Releasing the glass captures failed while disposing.", exception);
        }

        timer?.Dispose();
        timer = null;
        renderer?.Dispose();
        renderer = null;
        ReleaseNoise();
        ReleaseWinter();
        ReleaseDevice();
        if (selfHandle.IsAllocated)
        {
            selfHandle.Free();
        }

        if (callbacksPending)
        {
            log?.Invoke("Glass was disposed before this frame's callbacks ran; their request memory stays allocated.", null);
            return;
        }

        requests.Dispose();
        groups.Dispose();
        NativeMemory.Free(state);
    }

    [UnmanagedCallersOnly]
    private static void RenderCallback(ImDrawListPtr drawList, ImDrawCmdPtr command)
    {
        try
        {
            var request = (GlassRequest*)command.UserCallbackData;
            if (request == null || request->State == null || request->State->Disposed != 0)
            {
                return;
            }

            request->State->RanThisFrame++;
            var clipRect = command.ClipRect;
            if (GCHandle.FromIntPtr(request->State->LayerHandle).Target is GlassLayer layer)
            {
                layer.Render(request, in clipRect, drawList, command);
            }
        }
        catch (Exception)
        {
        }
    }

    private static void DrawFallback(ImDrawListPtr drawList, ReadOnlySpan<GlassShape> shapes, in GlassMaterial material)
    {
        var fill = GlassFallback.Fill(in material).ToAbgr();
        var rim = GlassFallback.Rim(in material).ToAbgr();
        for (var shapeIndex = 0; shapeIndex < shapes.Length; shapeIndex++)
        {
            var shape = shapes[shapeIndex];
            if (shape.IsRing)
            {
                DrawRingFallback(drawList, in shape, fill, rim);
            }
            else
            {
                DrawFilledFallback(drawList, in shape, fill, rim);
            }
        }
    }

    private static void DrawFilledFallback(ImDrawListPtr drawList, in GlassShape shape, uint fill, uint rim)
    {
        if (GlassFallback.IsCircle(in shape))
        {
            drawList.AddCircleFilled(shape.Center, shape.HalfSize.X, fill);
            drawList.AddCircle(shape.Center, shape.HalfSize.X - 0.5f, rim, 0, 1f);
            return;
        }

        var radius = GlassFallback.CornerRadius(in shape);
        drawList.AddRectFilled(shape.Min, shape.Max, fill, radius, ImDrawFlags.RoundCornersAll);
        drawList.AddRect(shape.Min, shape.Max, rim, radius, ImDrawFlags.RoundCornersAll, 1f);
    }

    private static void DrawRingFallback(ImDrawListPtr drawList, in GlassShape shape, uint fill, uint rim)
    {
        var band = GlassFallback.BandPath(in shape);
        if (GlassFallback.IsCircle(in shape))
        {
            drawList.AddCircle(band.Center, band.Width * 0.5f, fill, 0, shape.Thickness);
            drawList.AddCircle(shape.Center, shape.HalfSize.X - 0.5f, rim, 0, 1f);
            return;
        }

        drawList.AddRect(band.Min, band.Max, fill, GlassFallback.BandRadius(in shape), ImDrawFlags.RoundCornersAll, shape.Thickness);
        drawList.AddRect(shape.Min, shape.Max, rim, GlassFallback.CornerRadius(in shape), ImDrawFlags.RoundCornersAll, 1f);
    }

    private bool Record(ImDrawListPtr drawList, ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, bool fallback)
    {
        if (disposed || drawList.IsNull || shapes.Length == 0)
        {
            return false;
        }

        if (shapes.Length > GlassMaterial.MaxShapes)
        {
            shapes = shapes[..GlassMaterial.MaxShapes];
        }

        var clipMin = ImGui.GetClipRectMin(drawList);
        var clipMax = ImGui.GetClipRectMax(drawList);
        Span<GlassShape> visibleBuffer = stackalloc GlassShape[GlassMaterial.MaxShapes];
        var visibleCount = ShapeClipping.Visible(shapes, clipMin, clipMax, ShapeClipping.Reach(in material), visibleBuffer);
        if (visibleCount == 0)
        {
            return false;
        }

        ReadOnlySpan<GlassShape> visible = visibleBuffer[..visibleCount];
        if (material.Rime > 0f && material.RimeTexture == 0)
        {
            rimeWanted = true;
        }

        if (TryRecord(drawList, visible, in material, clipMin, clipMax))
        {
            return true;
        }

        if (fallback)
        {
            DrawFallback(drawList, visible, in material);
            DrawRimeFallback(drawList, visible, in material);
        }

        return false;
    }

    private bool CanRecordNow(out ImGuiViewportPtr viewport)
    {
        viewport = default;
        if (disposed || renderer == null || faulted || Suspended || multisampledTarget || ladder.Quality == GlassQuality.Flat)
        {
            return false;
        }

        var mainViewport = ImGui.GetMainViewport();
        viewport = ImGuiP.GetCurrentWindowRead().IsNull ? mainViewport : ImGui.GetWindowViewport();
        return !viewport.IsNull && viewport.ID == mainViewport.ID;
    }

    private bool TryRecord(ImDrawListPtr drawList, ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, Vector2 clipMin, Vector2 clipMax)
    {
        if (!CanRecordNow(out var viewport))
        {
            return false;
        }

        try
        {
            var effective = material.AtQuality(ladder.Quality);
            ApplyPointerLight(shapes, ref effective);
            var request = requests.Rent();
            request->State = state;
            request->Pack(shapes, in effective, viewport.Pos, frame);
            request->ClipMin = clipMin;
            request->ClipMax = clipMax;
            var windowRuns = ladder.Quality == GlassQuality.Reduced;
            if (TakeForTilt(request))
            {
                request->Group = null;
            }
            else if (frozenGroup != null && !effective.Layered)
            {
                request->Group = JoinFrozen(shapes, in effective);
            }
            else if (currentGroup != null && !effective.Layered)
            {
                request->Group = JoinGroup(drawList, shapes, in effective);
            }
            else if (currentGroup == null && ShareCaptures && SharedCapture.CanShare(in effective))
            {
                request->Group = windowRuns ? JoinWindowRun(drawList, shapes, in effective) : JoinSharedRun(drawList, shapes, in effective, clipMin, clipMax);
            }
            else if (!windowRuns || !effective.Layered)
            {
                sharedRun = null;
            }

            var callback = (delegate*<ImDrawListPtr, ImDrawCmdPtr, void>)(delegate* unmanaged<ImDrawListPtr, ImDrawCmdPtr, void>)&RenderCallback;
            ImGui.AddCallback(drawList, callback, request);
            ImGui.AddCallback(drawList, ImDrawCallbackEnum.ResetRenderState);
            recordedThisFrame++;
            if (request->Group != null)
            {
                request->Group->Mark((nint)drawList.Handle, drawList.VtxBuffer.Size);
                request->Group->MarkCommand(request, SharedCapture.FindCommand(drawList.Handle, request));
            }

            return true;
        }
        catch (Exception exception)
        {
            Fault(exception);
            return false;
        }
    }

    private GlassGroup* JoinGroup(ImDrawListPtr drawList, ReadOnlySpan<GlassShape> shapes, in GlassMaterial material)
    {
        if (AutoRegroup && !currentGroup->IsEmpty &&
            GlassGroup.ContentPaintedSince(currentGroup->LastDrawList, currentGroup->LastVertexCount, (nint)drawList.Handle, drawList.VtxBuffer.Size))
        {
            OpenGroup();
        }

        currentGroup->Include(shapes, in material, GlassRenderer.SamplingPad(in material));
        return currentGroup;
    }

    // A run opens at the first draw that can share and takes its capture when that draw's callback runs; later draws
    // join it only while what was painted after that point stays out of their sampling region.
    private GlassGroup* JoinSharedRun(ImDrawListPtr drawList, ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, Vector2 clipMin, Vector2 clipMax)
    {
        SharedCapture.SamplingRegion(shapes, in material, out var regionMin, out var regionMax);
        if (sharedRun == null || !SharedCapture.Admits(ref *sharedRun, drawList.Handle, in material, regionMin, regionMax))
        {
            sharedRun = RentGroup();
        }

        sharedRun->Include(shapes, in material, GlassRenderer.SamplingPad(in material));
        SharedCapture.CompositeRegion(shapes, in material, clipMin, clipMax, out var paintedMin, out var paintedMax);
        sharedRun->AddPainted(paintedMin, paintedMax);
        return sharedRun;
    }

    // At the Reduced rung a run takes in the window's glass whatever it overlaps, as a group does; the content under each
    // member is checked when the capture is taken (ScanWindowRun), in render order, since a section records its card
    // into a back channel after the controls in it.
    private GlassGroup* JoinWindowRun(ImDrawListPtr drawList, ReadOnlySpan<GlassShape> shapes, in GlassMaterial material)
    {
        SharedCapture.SamplingRegion(shapes, in material, out var regionMin, out var regionMax);
        var run = sharedRun;
        if (run == null || run->IsEmpty || run->LastDrawList != (nint)drawList.Handle || run->BlurLevels != material.BlurLevels ||
            run->BlurSpread != material.BlurSpread || !SharedCapture.CostsNoMore(run->RegionMin, run->RegionMax, regionMin, regionMax))
        {
            sharedRun = RentGroup();
            sharedRun->WindowRun = true;
        }

        sharedRun->Include(shapes, in material, GlassRenderer.SamplingPad(in material));
        return sharedRun;
    }

    private void ApplyPointerLight(ReadOnlySpan<GlassShape> shapes, ref GlassMaterial material)
    {
        if (!PointerLight || ReducedMotion || !pointer.IsActive)
        {
            return;
        }

        var distance = PointerLean.Distance(shapes, pointer.Position, out var nearestCenter);
        var weight = PointerLean.Weight(distance) * pointer.Presence;
        material.LightDirection = PointerLean.Lean(material.LightDirection, nearestCenter, pointer.Position, weight);
    }

    private void Render(GlassRequest* request, in Vector4 clipRect, ImDrawListPtr drawList, ImDrawCmdPtr command)
    {
        if (faulted || renderer == null || context == null || request->Frame != frame)
        {
            return;
        }

        ID3D11RenderTargetView* targetView = null;
        ID3D11Resource* resource = null;
        ID3D11Texture2D* texture = null;
        try
        {
            context->OMGetRenderTargets(1, &targetView, null);
            if (targetView == null)
            {
                return;
            }

            targetView->GetResource(&resource);
            if (resource == null)
            {
                return;
            }

            var queried = resource->QueryInterface(__uuidof<ID3D11Texture2D>(), (void**)&texture);
            if (queried.FAILED || texture == null)
            {
                return;
            }

            D3D11_TEXTURE2D_DESC description;
            texture->GetDesc(&description);
            if (description.SampleDesc.Count > 1)
            {
                multisampledTarget = true;
                return;
            }

            var origin = request->ViewportOrigin;
            var clip = ShapeClipping.ToTargetClip(in clipRect, origin, description.Width, description.Height);
            if (ShapeClipping.IsEmpty(in clip))
            {
                return;
            }

            Span<GlassShape> shapeBuffer = stackalloc GlassShape[GlassMaterial.MaxShapes];
            var count = request->CopyShapesTo(shapeBuffer, -origin);
            ReadOnlySpan<GlassShape> shapes = shapeBuffer[..count];
            timer?.BeforeDraw();
            try
            {
                RenderShapes(request, texture, targetView, shapes, clip, drawList, command, description.Width, description.Height);
            }
            finally
            {
                timer?.AfterDraw();
            }
        }
        catch (Exception exception)
        {
            Fault(exception);
        }
        finally
        {
            if (targetView != null)
            {
                context->OMSetRenderTargets(1, &targetView, null);
                targetView->Release();
            }

            if (texture != null)
            {
                texture->Release();
            }

            if (resource != null)
            {
                resource->Release();
            }

            if (request->Group != null)
            {
                CompleteGroupMember(request->Group);
            }
        }
    }

    private void RenderShapes(GlassRequest* request, ID3D11Texture2D* texture, ID3D11RenderTargetView* targetView,
        ReadOnlySpan<GlassShape> shapes, RECT clip, ImDrawListPtr drawList, ImDrawCmdPtr command, uint targetWidth, uint targetHeight)
    {
        var glassRenderer = renderer;
        if (glassRenderer == null)
        {
            return;
        }

        var group = request->Group;
        if (group == null)
        {
            DrawAlone(glassRenderer, request, texture, targetView, shapes, clip);
            return;
        }

        var slot = group->Index;
        if (!group->CaptureTried)
        {
            group->CaptureTried = true;
            if (group->Frozen)
            {
                groupCaptures[slot] = TakeFrozenCapture(glassRenderer, texture, group, request->ViewportOrigin);
            }
            else
            {
                groupCaptures[slot] = TakeGroupCapture(glassRenderer, texture, group, request->ViewportOrigin);
                if (groupCaptures[slot] != null && group->WindowRun)
                {
                    ScanWindowRun(group, drawList, command);
                }
            }
        }

        var capture = groupCaptures[slot];
        if (capture != null && !request->Alone)
        {
            Span<RECT> covered = stackalloc RECT[MaxCoveredRects];
            var coveredCount = CoveredByLaterMembers(glassRenderer, request, drawList, command, targetWidth, targetHeight, covered);
            glassRenderer.Composite(context, targetView, capture, shapes, in request->Material, clip, covered[..coveredCount]);
            return;
        }

        DrawAlone(glassRenderer, request, texture, targetView, shapes, clip);
    }

    private BackdropCapture? TakeGroupCapture(GlassRenderer glassRenderer, ID3D11Texture2D* texture, GlassGroup* group, Vector2 origin)
    {
        var blurLevels = Math.Clamp(group->BlurLevels, MinBlurLevels, MaxBlurLevels);
        var capture = glassRenderer.BeginCapture(context, texture, group->RegionMin - origin, group->RegionMax - origin, blurLevels, group->BlurSpread);
        if (capture != null)
        {
            capturesThisFrame++;
        }

        return capture;
    }

    // The interiors that members of the same group or run composite at full opacity later in this draw list, from the same
    // capture: what this member would put there is replaced whole, so the frame is the same without it. A member's place
    // is its callback's command, so glass that a channel split moved stays where it renders.
    private int CoveredByLaterMembers(GlassRenderer glassRenderer, GlassRequest* request, ImDrawListPtr drawList, ImDrawCmdPtr command,
        uint targetWidth, uint targetHeight, Span<RECT> covered)
    {
        var group = request->Group;
        if (group->Count < 2)
        {
            return 0;
        }

        var commands = drawList.Handle->CmdBuffer;
        var own = (int)(command.Handle - commands.Data);
        var origin = request->ViewportOrigin;
        Span<GlassShape> shapeBuffer = stackalloc GlassShape[GlassMaterial.MaxShapes];
        var count = 0;
        for (var index = 0; index < requests.Count && count < covered.Length; index++)
        {
            var other = requests.At(index);
            if (other == request || other->Group != group || other->Alone || other->Material.Opacity < 1f || CommandOf(commands, other) <= own)
            {
                continue;
            }

            var shapeCount = other->CopyShapesTo(shapeBuffer, -origin);
            var clipRect = new Vector4(other->ClipMin.X, other->ClipMin.Y, other->ClipMax.X, other->ClipMax.Y);
            var clip = ShapeClipping.ToTargetClip(in clipRect, origin, targetWidth, targetHeight);
            if (glassRenderer.TryCoveredRect(shapeBuffer[..shapeCount], in other->Material, clip, targetWidth, targetHeight, out var rect))
            {
                covered[count++] = rect;
            }
        }

        return count;
    }

    // Reads the window's commands after the capture in the order they render: content marks the cover, and each later
    // member of the run with content under its shape renders alone, from a capture of its own. A callback that is not
    // glass or a render state reset draws something unknown, so every member after it renders alone too.
    private void ScanWindowRun(GlassGroup* group, ImDrawListPtr drawList, ImDrawCmdPtr captureCommand)
    {
        windowCover.Start(group->RegionMin, group->RegionMax);
        var list = drawList.Handle;
        var commands = list->CmdBuffer;
        var unknown = false;
        for (var index = (int)(captureCommand.Handle - commands.Data) + 1; index < commands.Size; index++)
        {
            var command = commands.Data + index;
            if (command->UserCallback == null)
            {
                windowCover.MarkCommand(list, command);
                continue;
            }

            var callback = (nint)command->UserCallback;
            if (callback == RenderCallbackAddress)
            {
                var member = (GlassRequest*)command->UserCallbackData;
                if (member != null && member->Group == group)
                {
                    member->Alone = unknown || windowCover.AnyPainted(member, Vector2.Max(member->ClipMin, Vector2.Zero), member->ClipMax);
                }

                continue;
            }

            unknown |= callback != SharedCapture.ResetRenderStateCallback && callback != AdditiveCallbackAddress;
        }
    }

    private static int CommandOf(ImVector<ImDrawCmd> commands, GlassRequest* request)
    {
        for (var index = 0; index < commands.Size; index++)
        {
            if (commands.Data[index].UserCallbackData == request)
            {
                return index;
            }
        }

        return -1;
    }

    // The renderer's Draw captures the backdrop once for its shapes, unless the material is invisible, which it skips whole.
    private void DrawAlone(GlassRenderer glassRenderer, GlassRequest* request, ID3D11Texture2D* texture, ID3D11RenderTargetView* targetView,
        ReadOnlySpan<GlassShape> shapes, RECT clip)
    {
        glassRenderer.Draw(context, texture, targetView, shapes, in request->Material, clip);
        if (request->Material.Opacity > 0f)
        {
            capturesThisFrame++;
        }
    }

    // Runs for every member of a group whatever path its callback took, so the shared capture always goes back to the
    // pool with the last member instead of waiting for the next frame.
    private void CompleteGroupMember(GlassGroup* group)
    {
        group->Remaining--;
        if (group->Remaining > 0)
        {
            return;
        }

        var slot = group->Index;
        var capture = groupCaptures[slot];
        if (capture == null)
        {
            return;
        }

        groupCaptures[slot] = null;
        if (ReferenceEquals(capture, frozenCapture))
        {
            return;
        }

        try
        {
            renderer?.EndCapture(capture);
        }
        catch (Exception exception)
        {
            Fault(exception);
        }
    }

    private void OpenGroup()
    {
        currentGroup = RentGroup();
    }

    private GlassGroup* RentGroup()
    {
        var group = groups.Rent();
        var index = groups.Count - 1;
        group->Open(index);
        if (groupCaptures.Length < groups.Count)
        {
            Array.Resize(ref groupCaptures, Math.Max(groupCaptures.Length * 2, groups.Count));
        }

        return group;
    }

    private void ReleaseGroupCaptures()
    {
        renderer?.EndAllCapturesExcept(frozenCapture);
        Array.Clear(groupCaptures);
    }

    private void TryCreateRenderer()
    {
        var handle = deviceHandle();
        if (handle == 0)
        {
            return;
        }

        ID3D11Device* candidate = null;
        var queried = ((IUnknown*)handle)->QueryInterface(__uuidof<ID3D11Device>(), (void**)&candidate);
        if (queried.FAILED || candidate == null)
        {
            Fault(new InvalidOperationException("The host's device handle is not a Direct3D 11 device."));
            return;
        }

        ID3D11DeviceContext* immediate = null;
        candidate->GetImmediateContext(&immediate);
        if (immediate == null)
        {
            candidate->Release();
            Fault(new InvalidOperationException("The Direct3D 11 device has no immediate context."));
            return;
        }

        try
        {
            renderer = new GlassRenderer(candidate);
        }
        catch (Exception exception)
        {
            immediate->Release();
            candidate->Release();
            Fault(exception);
            return;
        }

        device = candidate;
        context = immediate;
        try
        {
            timer = new GpuTimer(candidate, immediate);
        }
        catch (Exception exception)
        {
            timer = null;
            log?.Invoke("GPU timing is off: the timestamp queries could not be created.", exception);
        }

        log?.Invoke("Glass is on.", null);
    }

    private void ReadTimer()
    {
        if (timer == null)
        {
            return;
        }

        timer.BeginFrame();
        GpuMilliseconds = timer.LastMilliseconds;
        GpuDraws = timer.LastDraws;
    }

    private void AdvancePointer()
    {
        var io = ImGui.GetIO();
        var deltaSeconds = Math.Clamp(io.DeltaTime, 0f, MaxDeltaSeconds);
        pointer.Advance(ImGui.IsMousePosValid(), io.MousePos, deltaSeconds);
    }

    private void ReleaseDevice()
    {
        if (context != null)
        {
            context->Release();
            context = null;
        }

        if (device != null)
        {
            device->Release();
            device = null;
        }
    }

    private void Fault(Exception exception)
    {
        if (faulted)
        {
            return;
        }

        faulted = true;
        log?.Invoke("Glass is off for this session; fallback fills draw from now on.", exception);
    }
}

/// <summary>Closes the group opened by <see cref="GlassLayer.Group"/> when disposed.</summary>
public readonly struct GlassGroupScope : IDisposable
{
    private readonly GlassLayer? layer;

    internal GlassGroupScope(GlassLayer layer)
    {
        this.layer = layer;
    }

    /// <summary>Closes the group; a <c>default</c> scope, which a host returns when it has no layer, disposes to nothing.</summary>
    public void Dispose() => layer?.EndGroup();
}

/// <summary>Ends the suspension opened by <see cref="GlassLayer.Suspend"/> when disposed. Disposing it again, or after an outer scope already closed it, changes nothing.</summary>
public readonly struct GlassSuspendScope : IDisposable
{
    private readonly GlassLayer? layer;
    private readonly int depth;

    internal GlassSuspendScope(GlassLayer layer, int depth)
    {
        this.layer = layer;
        this.depth = depth;
    }

    /// <inheritdoc />
    public void Dispose() => layer?.EndSuspend(depth);
}
