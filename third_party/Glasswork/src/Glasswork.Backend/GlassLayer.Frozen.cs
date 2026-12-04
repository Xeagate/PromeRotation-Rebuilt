using System;
using System.Numerics;
using Glasswork.Glass;
using TerraFX.Interop.DirectX;

namespace Glasswork.Backend;

public sealed unsafe partial class GlassLayer
{
    private BackdropCapture? frozenCapture;
    private GlassGroup* frozenGroup;
    private GlassGroup* frozenHolder;
    private ulong keptKey;
    private float keptBlurSpread;
    private uint keptTargetWidth;
    private uint keptTargetHeight;
    private DXGI_FORMAT keptFormat;
    private GlassQuality keptQuality;
    private int frozenDepth;
    private bool frozenOpenedThisFrame;
    private bool frozenStale;

    internal bool HasFrozenCapture => frozenCapture is { IsLive: true };

    /// <summary>
    /// Opens a frozen backdrop for an overlay that covers a still scene, such as a sheet, a search screen or a control
    /// panel at rest. Glass until <see cref="EndFrozen"/> shares one capture, as a group does, and the layer keeps that
    /// capture and its blur from frame to frame: while <paramref name="key"/>, the capture region, the blur and the target
    /// stay the same, later frames composite from the kept textures with no copy and no blur. The host owns the key and
    /// changes it, or calls <see cref="InvalidateFrozen"/>, whenever what lies behind the overlay changes; a changed
    /// backdrop under the same key keeps showing the captured one. A changed key, region, blur, target size or format, quality
    /// rung, or <see cref="ReleaseResources"/> recaptures. A frame that opens no frozen backdrop hands the kept capture back
    /// to the pool. One frozen backdrop is kept at a time: the first frozen scope that renders in a frame holds it, and
    /// another in the same frame captures as a group does. Nested scopes join the outer one and its key; layered glass
    /// inside still takes its own capture, and a group open around the scope takes a fresh capture after it ends.
    /// </summary>
    /// <param name="key">The host's name for what lies behind the overlay.</param>
    public void BeginFrozen(ulong key)
    {
        if (disposed)
        {
            return;
        }

        frozenDepth++;
        if (frozenDepth > 1)
        {
            return;
        }

        frozenOpenedThisFrame = true;
        sharedRun = null;
        frozenGroup = RentGroup();
        frozenGroup->Frozen = true;
        frozenGroup->FrozenKey = key;
    }

    /// <summary>Closes the frozen backdrop opened by <see cref="BeginFrozen"/>.</summary>
    public void EndFrozen()
    {
        if (disposed || frozenDepth == 0)
        {
            return;
        }

        frozenDepth--;
        if (frozenDepth > 0)
        {
            return;
        }

        frozenGroup = null;
        sharedRun = null;
        if (groupDepth > 0)
        {
            OpenGroup();
        }
    }

    /// <summary>A frozen backdrop for a using block; see <see cref="BeginFrozen"/>.</summary>
    /// <param name="key">The host's name for what lies behind the overlay.</param>
    public GlassFrozenScope Frozen(ulong key)
    {
        BeginFrozen(key);
        return new GlassFrozenScope(this);
    }

    /// <summary>The next frozen backdrop takes a fresh capture even under the same key, for a host that knows the scene behind changed but keeps its key.</summary>
    public void InvalidateFrozen()
    {
        frozenStale = true;
    }

    private GlassGroup* JoinFrozen(ReadOnlySpan<GlassShape> shapes, in GlassMaterial material)
    {
        frozenGroup->Include(shapes, in material, GlassRenderer.SamplingPad(in material));
        return frozenGroup;
    }

    private BackdropCapture? TakeFrozenCapture(GlassRenderer glassRenderer, ID3D11Texture2D* texture, GlassGroup* group, Vector2 origin)
    {
        if (frozenHolder != null)
        {
            group->Frozen = false;
            return TakeGroupCapture(glassRenderer, texture, group, origin);
        }

        D3D11_TEXTURE2D_DESC description;
        texture->GetDesc(&description);
        var regionMin = group->RegionMin - origin;
        var regionMax = group->RegionMax - origin;
        var blurLevels = Math.Clamp(group->BlurLevels, MinBlurLevels, MaxBlurLevels);
        frozenHolder = group;
        if (KeptCaptureFits(in description, regionMin, regionMax, blurLevels, group))
        {
            return frozenCapture;
        }

        DropFrozen();
        var capture = glassRenderer.BeginCapture(context, texture, regionMin, regionMax, blurLevels, group->BlurSpread);
        if (capture == null)
        {
            return null;
        }

        capturesThisFrame++;
        frozenCapture = capture;
        frozenStale = false;
        keptKey = group->FrozenKey;
        keptBlurSpread = group->BlurSpread;
        keptTargetWidth = description.Width;
        keptTargetHeight = description.Height;
        keptFormat = description.Format;
        keptQuality = ladder.Quality;
        return capture;
    }

    private bool KeptCaptureFits(in D3D11_TEXTURE2D_DESC description, Vector2 regionMin, Vector2 regionMax, int blurLevels, GlassGroup* group)
    {
        if (frozenCapture is not { IsLive: true } kept || frozenStale || keptKey != group->FrozenKey || keptQuality != ladder.Quality ||
            keptTargetWidth != description.Width || keptTargetHeight != description.Height || keptFormat != description.Format ||
            kept.BlurLevels != blurLevels || keptBlurSpread != group->BlurSpread)
        {
            return false;
        }

        if (!GlassRenderer.TryCaptureRegion(regionMin, regionMax, blurLevels, description.Width, description.Height, out var region))
        {
            return false;
        }

        var keptRegion = kept.Region;
        return region.left == keptRegion.left && region.top == keptRegion.top && region.right == keptRegion.right && region.bottom == keptRegion.bottom;
    }

    private void AdvanceFrozen()
    {
        frozenGroup = null;
        frozenHolder = null;
        frozenDepth = 0;
        if (!frozenOpenedThisFrame)
        {
            DropFrozen();
        }

        frozenOpenedThisFrame = false;
    }

    private void DropFrozen()
    {
        var kept = frozenCapture;
        frozenCapture = null;
        if (kept is { IsLive: true })
        {
            renderer?.EndCapture(kept);
        }
    }

    private void ForgetFrozen()
    {
        frozenCapture = null;
        frozenHolder = null;
    }
}

/// <summary>Closes the frozen backdrop opened by <see cref="GlassLayer.Frozen"/> when disposed.</summary>
public readonly struct GlassFrozenScope : IDisposable
{
    private readonly GlassLayer? layer;

    internal GlassFrozenScope(GlassLayer layer)
    {
        this.layer = layer;
    }

    /// <summary>Closes the frozen backdrop; a <c>default</c> scope, which a host returns when it has no layer, disposes to nothing.</summary>
    public void Dispose() => layer?.EndFrozen();
}
