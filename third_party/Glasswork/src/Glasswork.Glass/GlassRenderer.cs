using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.Windows.Windows;

namespace Glasswork.Glass;

/// <summary>
/// Draws glass onto a Direct3D 11 render target: copies the region behind the shapes, blurs it with dual Kawase into
/// float16 levels, then composites refraction, frost, light and shadow in one fullscreen pass under a scissor. The
/// caller restores whatever render state it needs afterwards; the renderer re-binds <c>targetView</c> itself.
/// Coordinates are target pixels. See docs/glass.md for the pipeline and docs/contract.md for the API.
/// </summary>
public sealed unsafe class GlassRenderer : IDisposable
{
    /// <summary>The shader stages baked by the Lab and embedded as bytecode.</summary>
    public static readonly (string EntryPoint, string Profile)[] Stages =
    [
        ("FullscreenVS", "vs_5_0"),
        ("DownsamplePS", "ps_5_0"),
        ("UpsamplePS", "ps_5_0"),
        ("GlassPS", "ps_5_0"),
        ("GlassFrostPS", "ps_5_0"),
        ("GlassInteriorPS", "ps_5_0"),
    ];

    private const int BucketSize = 64;
    private const float InteriorMargin = 1f;
    private const long MinimumInteriorPixels = 4096;
    private const int MaxInteriorPieces = 32;
    private const int MaxBlurLevels = 4;
    private const int MaxViewports = 16;
    private const float SamplingMargin = 4f;
    private const float StandInRadiusScale = 1.5f;
    private const float FlowWarpReach = 1.6f;
    private const float ScissorMargin = 2f;
    private const float CoordinateLimit = 1e6f;
    private const int RimeSlot = 3;
    private const int RimeSlots = 5;
    private const string SourceFileName = "Glass.hlsl";
    private const string SourceResourceName = "Glasswork.Glass.hlsl";
    private const string BytecodeResourcePrefix = "Glasswork.";
    private const string BytecodeResourceSuffix = ".cso";
    private const uint CompileFlags = (uint)(D3DCOMPILE.D3DCOMPILE_OPTIMIZATION_LEVEL3 | D3DCOMPILE.D3DCOMPILE_ENABLE_STRICTNESS |
                                             D3DCOMPILE.D3DCOMPILE_WARNINGS_ARE_ERRORS);
    private static readonly Vector2 DefaultLightDirection = Vector2.Normalize(new Vector2(-0.6f, -0.8f));

    private readonly ID3D11Device* device;
    private readonly List<CaptureEntry> pool = new();
    private ID3D11VertexShader* fullscreenShader;
    private ID3D11PixelShader* downsampleShader;
    private ID3D11PixelShader* upsampleShader;
    private ID3D11PixelShader* glassShader;
    private ID3D11PixelShader* frostShader;
    private ID3D11PixelShader* interiorShader;
    private ID3D11Buffer* blurConstantBuffer;
    private ID3D11Buffer* glassConstantBuffer;
    private ID3D11SamplerState* linearClampSampler;
    private ID3D11SamplerState* linearWrapSampler;
    private ID3D11ShaderResourceView* rimeView;
    private ID3D11ShaderResourceView* sizedView;
    private Vector2 sizedSize;
    private ID3D11BlendState* opaqueBlend;
    private ID3D11BlendState* premultipliedBlend;
    private ID3D11RasterizerState* scissorRasterizer;
    private ID3D11DepthStencilState* depthDisabled;
    private bool disposed;

    /// <summary>Creates the renderer on a device. With no source the embedded bytecode is used; with source the shader is compiled at runtime, for hot reload.</summary>
    /// <param name="device">The device the target belongs to.</param>
    /// <param name="shaderSource">HLSL to compile instead of the baked bytecode, or null.</param>
    public GlassRenderer(ID3D11Device* device, string? shaderSource = null)
    {
        if (device == null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        this.device = device;
        device->AddRef();
        try
        {
            CreateShaders(shaderSource);
            CreateStates();
            blurConstantBuffer = CreateConstantBuffer((uint)sizeof(BlurConstants));
            glassConstantBuffer = CreateConstantBuffer((uint)sizeof(GlassConstants));
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>How many pooled captures the renderer keeps alive.</summary>
    public int PooledCaptureCount => pool.Count;

    /// <summary>The bytes of texture memory the pooled captures hold.</summary>
    public long PooledBytes
    {
        get
        {
            var total = 0L;
            for (var index = 0; index < pool.Count; index++)
            {
                total += pool[index].Bytes;
            }

            return total;
        }
    }

    /// <summary>The flow warp amplitude in pixels for materials that leave <see cref="GlassMaterial.FlowWarp"/> at zero, driven by <see cref="FlowTime"/>; 0 keeps the glass still.</summary>
    public float FlowWarp { get; set; }

    /// <summary>Seconds that advance the flow warp.</summary>
    public float FlowTime { get; set; }

    /// <summary>The lens strength for materials that leave <see cref="GlassMaterial.Lens"/> at zero; 0 leaves the body flat.</summary>
    public float Lens { get; set; }

    internal IGlassPassClock? PassClock { get; set; }

    internal bool FrostComposite { get; set; } = true;

    internal bool InteriorSplit { get; set; } = true;

    // The rime a material without a texture of its own samples, an ImGui texture id (a shader resource view) the layer
    // owns; 0 leaves such materials without rime.
    internal nint RimeTexture
    {
        get => (nint)rimeView;
        set => rimeView = (ID3D11ShaderResourceView*)value;
    }

    /// <summary>Captures, blurs and composites glass for the shapes in one call.</summary>
    public void Draw(ID3D11DeviceContext* context, ID3D11Texture2D* target, ID3D11RenderTargetView* targetView,
        ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, RECT clip)
    {
        ThrowIfDisposed();
        ThrowIfNull(context, nameof(context));
        ThrowIfNull(target, nameof(target));
        ThrowIfNull(targetView, nameof(targetView));
        ValidateShapes(shapes);
        if (material.Opacity <= 0f)
        {
            return;
        }

        UnionBounds(shapes, out var boundsMin, out var boundsMax);
        var pad = SamplingPad(material) + (material.FlowWarp > 0f ? 0f : MathF.Abs(FlowWarp) * FlowWarpReach);
        var padding = new Vector2(pad, pad);
        var capture = BeginCapture(context, target, boundsMin - padding, boundsMax + padding, material.BlurLevels, material.BlurSpread);
        if (capture is null)
        {
            return;
        }

        try
        {
            Composite(context, targetView, capture, shapes, material, clip, ReadOnlySpan<RECT>.Empty);
        }
        finally
        {
            EndCapture(capture);
        }
    }

    /// <summary>Copies and blurs a region (already grown by <see cref="SamplingPad"/>) so several composites can share it. Null when the region is empty or the target is multisampled.</summary>
    public BackdropCapture? BeginCapture(ID3D11DeviceContext* context, ID3D11Texture2D* target, Vector2 regionMin,
        Vector2 regionMax, int blurLevels, float blurSpread)
    {
        ThrowIfDisposed();
        ThrowIfNull(context, nameof(context));
        ThrowIfNull(target, nameof(target));
        blurLevels = Math.Clamp(blurLevels, 1, MaxBlurLevels);
        D3D11_TEXTURE2D_DESC targetDescription;
        target->GetDesc(&targetDescription);
        if (targetDescription.SampleDesc.Count > 1)
        {
            return null;
        }

        if (!TryCaptureRegion(regionMin, regionMax, blurLevels, targetDescription.Width, targetDescription.Height, out var region))
        {
            return null;
        }

        var left = region.left;
        var top = region.top;
        var right = region.right;
        var bottom = region.bottom;
        var width = (uint)(right - left);
        var height = (uint)(bottom - top);
        var entry = AcquireEntry(RoundUpToBucket(width), RoundUpToBucket(height), targetDescription.Format);
        var capture = entry.Capture;
        capture.Region = region;
        capture.Width = width;
        capture.Height = height;
        capture.Bytes = entry.Bytes;
        capture.BlurLevels = blurLevels;
        capture.IsLive = true;

        var box = new D3D11_BOX { left = (uint)left, top = (uint)top, front = 0, right = (uint)right, bottom = (uint)bottom, back = 1 };
        context->CopySubresourceRegion((ID3D11Resource*)entry.Copy, 0, 0, 0, 0, (ID3D11Resource*)target, 0, &box);
        PassClock?.PassEnded(GlassPass.Copy, 0, width, height);
        Blur(context, entry, width, height, blurLevels, MathF.Max(blurSpread, 0f));
        return capture;
    }

    /// <summary>Composites glass for the shapes from a shared capture.</summary>
    public void Composite(ID3D11DeviceContext* context, ID3D11RenderTargetView* targetView, BackdropCapture capture,
        ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, RECT clip) =>
        Composite(context, targetView, capture, shapes, in material, clip, ReadOnlySpan<RECT>.Empty);

    /// <summary>
    /// Composites glass from a shared capture, leaving out the parts of its interior in <paramref name="covered"/>: rects
    /// that glass composited later from the same capture writes with full opacity (<see cref="TryCoveredRect"/>), so
    /// whatever this composite put there would be replaced whole and the frame is the same without it.
    /// </summary>
    internal void Composite(ID3D11DeviceContext* context, ID3D11RenderTargetView* targetView, BackdropCapture capture,
        ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, RECT clip, ReadOnlySpan<RECT> covered)
    {
        ThrowIfDisposed();
        ThrowIfNull(context, nameof(context));
        ThrowIfNull(targetView, nameof(targetView));
        ArgumentNullException.ThrowIfNull(capture);
        ValidateShapes(shapes);
        var entry = EntryOf(capture);
        if (!capture.IsLive)
        {
            throw new ArgumentException("The capture has already been ended.", nameof(capture));
        }

        ID3D11DepthStencilView* previousDepth = null;
        context->OMGetRenderTargets(0, null, &previousDepth);
        try
        {
            if (material.Opacity > 0f && TargetSize(targetView, out var targetWidth, out var targetHeight))
            {
                CompositeInto(context, targetView, previousDepth, entry, shapes, material, clip, targetWidth, targetHeight, covered);
            }
            else
            {
                context->OMSetRenderTargets(1, &targetView, previousDepth);
            }
        }
        finally
        {
            Release(ref previousDepth);
        }
    }

    /// <summary>Returns a capture's textures to the pool.</summary>
    public void EndCapture(BackdropCapture capture)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(capture);
        var entry = EntryOf(capture);
        entry.InUse = false;
        capture.IsLive = false;
    }

    /// <summary>Returns every checked-out capture to the pool, for a host that lost track of them.</summary>
    public void EndAllCaptures() => EndAllCapturesExcept(null);

    // A frozen backdrop keeps its capture checked out across frames, while every other capture goes back each frame.
    internal void EndAllCapturesExcept(BackdropCapture? kept)
    {
        ThrowIfDisposed();
        for (var index = 0; index < pool.Count; index++)
        {
            var entry = pool[index];
            if (kept is not null && ReferenceEquals(entry.Capture, kept))
            {
                continue;
            }

            entry.InUse = false;
            entry.Capture.IsLive = false;
        }
    }

    // The region BeginCapture copies for a padded region: snapped out to the coarsest blur texel and clipped to the target.
    internal static bool TryCaptureRegion(Vector2 regionMin, Vector2 regionMax, int blurLevels, uint targetWidth, uint targetHeight, out RECT region)
    {
        var snap = 1 << Math.Clamp(blurLevels, 1, MaxBlurLevels);
        var left = Math.Max(FloorToMultiple(regionMin.X, snap), 0);
        var top = Math.Max(FloorToMultiple(regionMin.Y, snap), 0);
        var right = Math.Min(CeilingToMultiple(regionMax.X, snap), (int)targetWidth);
        var bottom = Math.Min(CeilingToMultiple(regionMax.Y, snap), (int)targetHeight);
        region = new RECT(left, top, right, bottom);
        return right > left && bottom > top;
    }

    /// <summary>Frees every pooled texture after ending the captures that used them, for a resize or a quiet period; the shaders stay.</summary>
    public void ReleasePool()
    {
        ThrowIfDisposed();
        EndAllCaptures();
        for (var index = 0; index < pool.Count; index++)
        {
            pool[index].ReleaseTextures();
        }

        pool.Clear();
    }

    /// <summary>How far outside a shape the composite reads for this material: the refraction reach plus the blur reach plus a margin.</summary>
    public static float SamplingPad(in GlassMaterial material)
    {
        var refractiveIndex = MathF.Max(material.RefractiveIndex, 1.0001f);
        var refraction = MathF.Max(material.Depth, 0f) * MathF.Sqrt(refractiveIndex * refractiveIndex - 1f) *
                         (1f + MathF.Abs(material.Dispersion));
        var levels = Math.Clamp(material.BlurLevels, 1, MaxBlurLevels);
        var blur = MathF.Max(material.BlurSpread, 0f) * (1 << levels) * 2f;
        var flow = MathF.Abs(material.FlowWarp) * FlowWarpReach;
        return refraction + blur + flow + SamplingMargin;
    }

    /// <summary>
    /// The bezel the composite uses for these shapes: the material's, clamped to half the thinnest band when every shape
    /// is a ring, so a band narrower than two bezels reads as one smooth tube instead of two rims meeting in a crease.
    /// </summary>
    public static float EffectiveBezel(in GlassMaterial material, ReadOnlySpan<GlassShape> shapes)
    {
        var bezel = MathF.Max(material.Bezel, 1f);
        if (shapes.Length == 0)
        {
            return bezel;
        }

        var halfBand = float.PositiveInfinity;
        for (var shapeIndex = 0; shapeIndex < shapes.Length; shapeIndex++)
        {
            if (!shapes[shapeIndex].IsRing)
            {
                return bezel;
            }

            halfBand = MathF.Min(halfBand, shapes[shapeIndex].Thickness * 0.5f);
        }

        return MathF.Max(MathF.Min(bezel, halfBand), 1f);
    }

    /// <summary>Compiles one stage of the shader to bytecode.</summary>
    public static byte[] CompileStage(string source, string entryPoint, string profile)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(entryPoint);
        ArgumentNullException.ThrowIfNull(profile);
        var sourceBytes = Encoding.UTF8.GetBytes(source);
        var nameBytes = Encoding.ASCII.GetBytes(SourceFileName + "\0");
        var entryBytes = Encoding.ASCII.GetBytes(entryPoint + "\0");
        var profileBytes = Encoding.ASCII.GetBytes(profile + "\0");
        ID3DBlob* code = null;
        ID3DBlob* errors = null;
        HRESULT result;
        fixed (byte* sourcePointer = sourceBytes)
        fixed (byte* namePointer = nameBytes)
        fixed (byte* entryPointer = entryBytes)
        fixed (byte* profilePointer = profileBytes)
        {
            result = DirectX.D3DCompile(sourcePointer, (nuint)sourceBytes.Length, (sbyte*)namePointer, null, null,
                (sbyte*)entryPointer, (sbyte*)profilePointer, CompileFlags, 0, &code, &errors);
        }

        try
        {
            if (result.FAILED || code == null)
            {
                var message = errors != null
                    ? Marshal.PtrToStringAnsi((nint)errors->GetBufferPointer(), (int)errors->GetBufferSize())
                    : string.Empty;
                throw new InvalidOperationException($"Compiling {entryPoint} ({profile}) failed (0x{result.Value:X8}). {message}");
            }

            var bytecode = new byte[(int)code->GetBufferSize()];
            new ReadOnlySpan<byte>(code->GetBufferPointer(), bytecode.Length).CopyTo(bytecode);
            return bytecode;
        }
        finally
        {
            Release(ref code);
            Release(ref errors);
        }
    }

    /// <summary>The embedded HLSL source.</summary>
    public static string LoadEmbeddedShader()
    {
        using var stream = OpenResource(SourceResourceName);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private ID3D11ShaderResourceView* RimeViewFor(in GlassMaterial material) =>
        material.RimeTexture != 0 ? (ID3D11ShaderResourceView*)material.RimeTexture : rimeView;

    // A material's own rime texture is the caller's; its size is read once per texture it switches to.
    private Vector2 SizeOf(ID3D11ShaderResourceView* view)
    {
        if (view != sizedView)
        {
            sizedView = view;
            sizedSize = TextureSize(view);
        }

        return sizedSize;
    }

    internal static Vector2 TextureSize(ID3D11ShaderResourceView* view)
    {
        ID3D11Resource* resource = null;
        view->GetResource(&resource);
        if (resource == null)
        {
            return Vector2.Zero;
        }

        ID3D11Texture2D* texture = null;
        var found = resource->QueryInterface(__uuidof<ID3D11Texture2D>(), (void**)&texture).SUCCEEDED && texture != null;
        resource->Release();
        if (!found)
        {
            return Vector2.Zero;
        }

        D3D11_TEXTURE2D_DESC description;
        texture->GetDesc(&description);
        texture->Release();
        return new Vector2(description.Width, description.Height);
    }

    /// <summary>
    /// Releases every capture in the pool, live ones included, then the pipeline states, the constant buffers and the
    /// shaders, and lets go of the device it was created on. Dispose it after the last <see cref="Draw"/> or
    /// <see cref="Composite(ID3D11DeviceContext*, ID3D11RenderTargetView*, BackdropCapture, ReadOnlySpan{GlassShape}, in GlassMaterial, RECT)"/> and before the device is released; a <see cref="GpuTimer"/> around its draws is disposed
    /// on its own.
    /// </summary>
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        for (var index = 0; index < pool.Count; index++)
        {
            pool[index].ReleaseTextures();
        }

        pool.Clear();
        Release(ref depthDisabled);
        Release(ref scissorRasterizer);
        Release(ref premultipliedBlend);
        Release(ref opaqueBlend);
        Release(ref linearWrapSampler);
        Release(ref linearClampSampler);
        Release(ref glassConstantBuffer);
        Release(ref blurConstantBuffer);
        Release(ref interiorShader);
        Release(ref frostShader);
        Release(ref glassShader);
        Release(ref upsampleShader);
        Release(ref downsampleShader);
        Release(ref fullscreenShader);
        device->Release();
    }

    private static Stream OpenResource(string name) =>
        typeof(GlassRenderer).Assembly.GetManifestResourceStream(name) ??
        throw new InvalidOperationException($"The embedded resource '{name}' is missing. Baked stages come from Glasswork.Lab --bake src/Glasswork.Glass/Shaders/Compiled.");

    private static byte[] LoadEmbeddedBytecode(string entryPoint)
    {
        using var stream = OpenResource(BytecodeResourcePrefix + entryPoint + BytecodeResourceSuffix);
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }

    private static void ThrowIfNull(void* pointer, string name)
    {
        if (pointer == null)
        {
            throw new ArgumentNullException(name);
        }
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(disposed, this);

    private static void ThrowIfFailed(HRESULT result, string what)
    {
        if (result.FAILED)
        {
            throw new InvalidOperationException($"Direct3D could not create the {what} (0x{result.Value:X8}).");
        }
    }

    private static void Release<T>(ref T* pointer) where T : unmanaged
    {
        if (pointer == null)
        {
            return;
        }

        ((IUnknown*)pointer)->Release();
        pointer = null;
    }

    private static void ValidateShapes(ReadOnlySpan<GlassShape> shapes)
    {
        if (shapes.Length == 0 || shapes.Length > GlassMaterial.MaxShapes)
        {
            throw new ArgumentException($"A glass draw takes 1 to {GlassMaterial.MaxShapes} shapes.", nameof(shapes));
        }
    }

    private static void UnionBounds(ReadOnlySpan<GlassShape> shapes, out Vector2 boundsMin, out Vector2 boundsMax)
    {
        boundsMin = shapes[0].Min;
        boundsMax = shapes[0].Max;
        for (var index = 1; index < shapes.Length; index++)
        {
            boundsMin = Vector2.Min(boundsMin, shapes[index].Min);
            boundsMax = Vector2.Max(boundsMax, shapes[index].Max);
        }
    }

    private static int FloorToMultiple(float value, int multiple) =>
        (int)MathF.Floor(Math.Clamp(value, -CoordinateLimit, CoordinateLimit) / multiple) * multiple;

    private static int CeilingToMultiple(float value, int multiple) =>
        (int)MathF.Ceiling(Math.Clamp(value, -CoordinateLimit, CoordinateLimit) / multiple) * multiple;

    private static uint RoundUpToBucket(uint size) => (size + BucketSize - 1) / BucketSize * BucketSize;

    private static uint UsedAtLevel(uint size, int level) => Math.Max(1u, (size + (1u << level) - 1) >> level);

    private static uint AllocatedAtLevel(uint bucket, int level) => Math.Max(1u, bucket >> level);

    private static long BytesPerPixel(DXGI_FORMAT format) => format switch
    {
        DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_FLOAT or DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_UNORM => 8,
        DXGI_FORMAT.DXGI_FORMAT_R32G32B32A32_FLOAT => 16,
        _ => 4,
    };

    private static bool TargetSize(ID3D11RenderTargetView* targetView, out uint width, out uint height)
    {
        width = 0;
        height = 0;
        ID3D11Resource* resource = null;
        targetView->GetResource(&resource);
        if (resource == null)
        {
            return false;
        }

        try
        {
            D3D11_RESOURCE_DIMENSION dimension;
            resource->GetType(&dimension);
            if (dimension != D3D11_RESOURCE_DIMENSION.D3D11_RESOURCE_DIMENSION_TEXTURE2D)
            {
                return false;
            }

            D3D11_TEXTURE2D_DESC description;
            ((ID3D11Texture2D*)resource)->GetDesc(&description);
            width = description.Width;
            height = description.Height;
            return width > 0 && height > 0;
        }
        finally
        {
            Release(ref resource);
        }
    }

    private static RECT Intersect(RECT first, RECT second) => new(
        Math.Max(first.left, second.left), Math.Max(first.top, second.top),
        Math.Min(first.right, second.right), Math.Min(first.bottom, second.bottom));

    private static bool IsEmpty(RECT rect) => rect.right <= rect.left || rect.bottom <= rect.top;

    private void CreateShaders(string? shaderSource)
    {
        for (var index = 0; index < Stages.Length; index++)
        {
            var (entryPoint, profile) = Stages[index];
            var bytecode = shaderSource is null ? LoadEmbeddedBytecode(entryPoint) : CompileStage(shaderSource, entryPoint, profile);
            fixed (byte* pointer = bytecode)
            {
                if (index == 0)
                {
                    ID3D11VertexShader* shader = null;
                    ThrowIfFailed(device->CreateVertexShader(pointer, (nuint)bytecode.Length, null, &shader), entryPoint);
                    fullscreenShader = shader;
                    continue;
                }

                ID3D11PixelShader* pixelShader = null;
                ThrowIfFailed(device->CreatePixelShader(pointer, (nuint)bytecode.Length, null, &pixelShader), entryPoint);
                switch (index)
                {
                    case 1:
                        downsampleShader = pixelShader;
                        break;
                    case 2:
                        upsampleShader = pixelShader;
                        break;
                    case 3:
                        glassShader = pixelShader;
                        break;
                    case 4:
                        frostShader = pixelShader;
                        break;
                    default:
                        interiorShader = pixelShader;
                        break;
                }
            }
        }
    }

    private void CreateStates()
    {
        var samplerDescription = new D3D11_SAMPLER_DESC
        {
            Filter = D3D11_FILTER.D3D11_FILTER_MIN_MAG_MIP_LINEAR,
            AddressU = D3D11_TEXTURE_ADDRESS_MODE.D3D11_TEXTURE_ADDRESS_CLAMP,
            AddressV = D3D11_TEXTURE_ADDRESS_MODE.D3D11_TEXTURE_ADDRESS_CLAMP,
            AddressW = D3D11_TEXTURE_ADDRESS_MODE.D3D11_TEXTURE_ADDRESS_CLAMP,
            ComparisonFunc = D3D11_COMPARISON_FUNC.D3D11_COMPARISON_NEVER,
            MinLOD = 0f,
            MaxLOD = D3D11.D3D11_FLOAT32_MAX,
        };
        ID3D11SamplerState* sampler = null;
        ThrowIfFailed(device->CreateSamplerState(&samplerDescription, &sampler), "sampler state");
        linearClampSampler = sampler;
        samplerDescription.AddressU = D3D11_TEXTURE_ADDRESS_MODE.D3D11_TEXTURE_ADDRESS_WRAP;
        samplerDescription.AddressV = D3D11_TEXTURE_ADDRESS_MODE.D3D11_TEXTURE_ADDRESS_WRAP;
        samplerDescription.AddressW = D3D11_TEXTURE_ADDRESS_MODE.D3D11_TEXTURE_ADDRESS_WRAP;
        ID3D11SamplerState* wrapSampler = null;
        ThrowIfFailed(device->CreateSamplerState(&samplerDescription, &wrapSampler), "wrapping sampler state");
        linearWrapSampler = wrapSampler;

        opaqueBlend = CreateBlendState(false);
        premultipliedBlend = CreateBlendState(true);

        var rasterizerDescription = new D3D11_RASTERIZER_DESC
        {
            FillMode = D3D11_FILL_MODE.D3D11_FILL_SOLID,
            CullMode = D3D11_CULL_MODE.D3D11_CULL_NONE,
            FrontCounterClockwise = BOOL.FALSE,
            DepthClipEnable = BOOL.TRUE,
            ScissorEnable = BOOL.TRUE,
            MultisampleEnable = BOOL.FALSE,
            AntialiasedLineEnable = BOOL.FALSE,
        };
        ID3D11RasterizerState* rasterizer = null;
        ThrowIfFailed(device->CreateRasterizerState(&rasterizerDescription, &rasterizer), "rasterizer state");
        scissorRasterizer = rasterizer;

        var depthDescription = new D3D11_DEPTH_STENCIL_DESC
        {
            DepthEnable = BOOL.FALSE,
            DepthWriteMask = D3D11_DEPTH_WRITE_MASK.D3D11_DEPTH_WRITE_MASK_ZERO,
            DepthFunc = D3D11_COMPARISON_FUNC.D3D11_COMPARISON_ALWAYS,
            StencilEnable = BOOL.FALSE,
        };
        ID3D11DepthStencilState* depthState = null;
        ThrowIfFailed(device->CreateDepthStencilState(&depthDescription, &depthState), "depth-stencil state");
        depthDisabled = depthState;
    }

    private ID3D11BlendState* CreateBlendState(bool premultiplied)
    {
        var description = new D3D11_BLEND_DESC { AlphaToCoverageEnable = BOOL.FALSE, IndependentBlendEnable = BOOL.FALSE };
        ref var target = ref description.RenderTarget[0];
        target.BlendEnable = premultiplied ? BOOL.TRUE : BOOL.FALSE;
        target.SrcBlend = D3D11_BLEND.D3D11_BLEND_ONE;
        target.DestBlend = D3D11_BLEND.D3D11_BLEND_INV_SRC_ALPHA;
        target.BlendOp = D3D11_BLEND_OP.D3D11_BLEND_OP_ADD;
        target.SrcBlendAlpha = D3D11_BLEND.D3D11_BLEND_ONE;
        target.DestBlendAlpha = D3D11_BLEND.D3D11_BLEND_INV_SRC_ALPHA;
        target.BlendOpAlpha = D3D11_BLEND_OP.D3D11_BLEND_OP_ADD;
        target.RenderTargetWriteMask = (byte)D3D11_COLOR_WRITE_ENABLE.D3D11_COLOR_WRITE_ENABLE_ALL;
        ID3D11BlendState* state = null;
        ThrowIfFailed(device->CreateBlendState(&description, &state), premultiplied ? "premultiplied blend state" : "opaque blend state");
        return state;
    }

    private ID3D11Buffer* CreateConstantBuffer(uint byteWidth)
    {
        var description = new D3D11_BUFFER_DESC
        {
            ByteWidth = byteWidth,
            Usage = D3D11_USAGE.D3D11_USAGE_DYNAMIC,
            BindFlags = (uint)D3D11_BIND_FLAG.D3D11_BIND_CONSTANT_BUFFER,
            CPUAccessFlags = (uint)D3D11_CPU_ACCESS_FLAG.D3D11_CPU_ACCESS_WRITE,
        };
        ID3D11Buffer* buffer = null;
        ThrowIfFailed(device->CreateBuffer(&description, null, &buffer), "constant buffer");
        return buffer;
    }

    private ID3D11Texture2D* CreateTexture(uint width, uint height, DXGI_FORMAT format, uint bindFlags, string what)
    {
        var description = new D3D11_TEXTURE2D_DESC
        {
            Width = width,
            Height = height,
            MipLevels = 1,
            ArraySize = 1,
            Format = format,
            SampleDesc = new DXGI_SAMPLE_DESC { Count = 1, Quality = 0 },
            Usage = D3D11_USAGE.D3D11_USAGE_DEFAULT,
            BindFlags = bindFlags,
        };
        ID3D11Texture2D* texture = null;
        ThrowIfFailed(device->CreateTexture2D(&description, null, &texture), what);
        return texture;
    }

    private ID3D11ShaderResourceView* CreateShaderResourceView(ID3D11Texture2D* texture, string what)
    {
        ID3D11ShaderResourceView* view = null;
        ThrowIfFailed(device->CreateShaderResourceView((ID3D11Resource*)texture, null, &view), what);
        return view;
    }

    private ID3D11RenderTargetView* CreateRenderTargetView(ID3D11Texture2D* texture, string what)
    {
        ID3D11RenderTargetView* view = null;
        ThrowIfFailed(device->CreateRenderTargetView((ID3D11Resource*)texture, null, &view), what);
        return view;
    }

    private CaptureEntry EntryOf(BackdropCapture capture)
    {
        if (capture.PoolIndex < 0 || capture.PoolIndex >= pool.Count || !ReferenceEquals(pool[capture.PoolIndex].Capture, capture))
        {
            throw new ArgumentException("The capture does not belong to this renderer.", nameof(capture));
        }

        return pool[capture.PoolIndex];
    }

    private CaptureEntry AcquireEntry(uint bucketWidth, uint bucketHeight, DXGI_FORMAT format)
    {
        CaptureEntry? fitting = null;
        CaptureEntry? largestFree = null;
        for (var index = 0; index < pool.Count; index++)
        {
            var entry = pool[index];
            if (entry.InUse)
            {
                continue;
            }

            if (largestFree is null || entry.Area > largestFree.Area)
            {
                largestFree = entry;
            }

            if (entry.Format != format || entry.BucketWidth < bucketWidth || entry.BucketHeight < bucketHeight)
            {
                continue;
            }

            if (fitting is null || entry.Area > fitting.Area)
            {
                fitting = entry;
            }
        }

        if (fitting is null)
        {
            fitting = largestFree ?? AddEntry();
            var grownWidth = fitting.Format == format ? Math.Max(fitting.BucketWidth, bucketWidth) : bucketWidth;
            var grownHeight = fitting.Format == format ? Math.Max(fitting.BucketHeight, bucketHeight) : bucketHeight;
            AllocateEntry(fitting, grownWidth, grownHeight, format);
        }

        fitting.InUse = true;
        return fitting;
    }

    private CaptureEntry AddEntry()
    {
        var entry = new CaptureEntry();
        entry.Capture.PoolIndex = pool.Count;
        pool.Add(entry);
        return entry;
    }

    private void AllocateEntry(CaptureEntry entry, uint bucketWidth, uint bucketHeight, DXGI_FORMAT format)
    {
        entry.ReleaseTextures();
        entry.BucketWidth = bucketWidth;
        entry.BucketHeight = bucketHeight;
        entry.Format = format;
        entry.Copy = CreateTexture(bucketWidth, bucketHeight, format, (uint)D3D11_BIND_FLAG.D3D11_BIND_SHADER_RESOURCE, "capture copy");
        entry.CopyView = CreateShaderResourceView(entry.Copy, "capture copy view");
        var bytes = (long)bucketWidth * bucketHeight * BytesPerPixel(format);
        const uint levelBindFlags = (uint)(D3D11_BIND_FLAG.D3D11_BIND_SHADER_RESOURCE | D3D11_BIND_FLAG.D3D11_BIND_RENDER_TARGET);
        for (var level = 0; level < MaxBlurLevels; level++)
        {
            var width = AllocatedAtLevel(bucketWidth, level + 1);
            var height = AllocatedAtLevel(bucketHeight, level + 1);
            var texture = CreateTexture(width, height, DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_FLOAT, levelBindFlags, "blur level");
            entry.Levels[level] = texture;
            entry.LevelViews[level] = CreateShaderResourceView(texture, "blur level view");
            entry.LevelTargets[level] = CreateRenderTargetView(texture, "blur level target");
            bytes += (long)width * height * BytesPerPixel(DXGI_FORMAT.DXGI_FORMAT_R16G16B16A16_FLOAT);
        }

        entry.Bytes = bytes;
    }

    private void WriteConstants<T>(ID3D11DeviceContext* context, ID3D11Buffer* buffer, in T value) where T : unmanaged
    {
        D3D11_MAPPED_SUBRESOURCE mapped;
        var result = context->Map((ID3D11Resource*)buffer, 0, D3D11_MAP.D3D11_MAP_WRITE_DISCARD, 0, &mapped);
        if (result.FAILED)
        {
            throw new InvalidOperationException($"Direct3D could not map a constant buffer (0x{result.Value:X8}).");
        }

        *(T*)mapped.pData = value;
        context->Unmap((ID3D11Resource*)buffer, 0);
    }

    private void BindCommonState(ID3D11DeviceContext* context)
    {
        context->IASetInputLayout(null);
        context->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY.D3D11_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
        context->VSSetShader(fullscreenShader, null, 0);
        context->RSSetState(scissorRasterizer);
        context->OMSetDepthStencilState(depthDisabled, 0);
        var sampler = linearClampSampler;
        context->PSSetSamplers(0, 1, &sampler);
    }

    private void Blur(ID3D11DeviceContext* context, CaptureEntry entry, uint usedWidth, uint usedHeight, int levels, float spread)
    {
        ID3D11RenderTargetView* previousTarget = null;
        ID3D11DepthStencilView* previousDepth = null;
        context->OMGetRenderTargets(1, &previousTarget, &previousDepth);
        var viewportCount = (uint)MaxViewports;
        var viewports = stackalloc D3D11_VIEWPORT[MaxViewports];
        context->RSGetViewports(&viewportCount, viewports);
        var scissorCount = (uint)MaxViewports;
        var scissors = stackalloc RECT[MaxViewports];
        context->RSGetScissorRects(&scissorCount, scissors);
        try
        {
            BindCommonState(context);
            context->OMSetBlendState(opaqueBlend, null, 0xFFFFFFFF);
            var constants = blurConstantBuffer;
            context->PSSetConstantBuffers(0, 1, &constants);
            for (var level = 1; level <= levels; level++)
            {
                var source = level == 1 ? entry.CopyView : entry.LevelViews[level - 2];
                BlurPass(context, downsampleShader, source, entry.LevelTargets[level - 1],
                    UsedAtLevel(usedWidth, level - 1), UsedAtLevel(usedHeight, level - 1),
                    AllocatedAtLevel(entry.BucketWidth, level - 1), AllocatedAtLevel(entry.BucketHeight, level - 1),
                    UsedAtLevel(usedWidth, level), UsedAtLevel(usedHeight, level), 2f, spread * 0.5f);
                PassClock?.PassEnded(GlassPass.Downsample, level, UsedAtLevel(usedWidth, level), UsedAtLevel(usedHeight, level));
            }

            for (var level = levels - 1; level >= 1; level--)
            {
                BlurPass(context, upsampleShader, entry.LevelViews[level], entry.LevelTargets[level - 1],
                    UsedAtLevel(usedWidth, level + 1), UsedAtLevel(usedHeight, level + 1),
                    AllocatedAtLevel(entry.BucketWidth, level + 1), AllocatedAtLevel(entry.BucketHeight, level + 1),
                    UsedAtLevel(usedWidth, level), UsedAtLevel(usedHeight, level), 0.5f, spread * 0.25f);
                PassClock?.PassEnded(GlassPass.Upsample, level, UsedAtLevel(usedWidth, level), UsedAtLevel(usedHeight, level));
            }

            ID3D11ShaderResourceView* nullView = null;
            context->PSSetShaderResources(0, 1, &nullView);
        }
        finally
        {
            context->OMSetRenderTargets(1, &previousTarget, previousDepth);
            if (viewportCount > 0)
            {
                context->RSSetViewports(viewportCount, viewports);
            }

            if (scissorCount > 0)
            {
                context->RSSetScissorRects(scissorCount, scissors);
            }

            Release(ref previousTarget);
            Release(ref previousDepth);
        }
    }

    private void BlurPass(ID3D11DeviceContext* context, ID3D11PixelShader* shader, ID3D11ShaderResourceView* source,
        ID3D11RenderTargetView* destination, uint sourceUsedWidth, uint sourceUsedHeight, uint sourceAllocatedWidth,
        uint sourceAllocatedHeight, uint destinationWidth, uint destinationHeight, float scale, float offset)
    {
        var constants = new BlurConstants
        {
            Source = new Vector4(sourceUsedWidth, sourceUsedHeight, 1f / sourceAllocatedWidth, 1f / sourceAllocatedHeight),
            Mapping = new Vector4(scale, offset, 0f, 0f),
        };
        WriteConstants(context, blurConstantBuffer, constants);
        ID3D11ShaderResourceView* nullView = null;
        context->PSSetShaderResources(0, 1, &nullView);
        context->OMSetRenderTargets(1, &destination, null);
        var viewport = new D3D11_VIEWPORT
        {
            TopLeftX = 0f,
            TopLeftY = 0f,
            Width = destinationWidth,
            Height = destinationHeight,
            MinDepth = 0f,
            MaxDepth = 1f,
        };
        context->RSSetViewports(1, &viewport);
        var scissor = new RECT(0, 0, (int)destinationWidth, (int)destinationHeight);
        context->RSSetScissorRects(1, &scissor);
        context->PSSetShaderResources(0, 1, &source);
        context->PSSetShader(shader, null, 0);
        context->Draw(3, 0);
    }

    private void CompositeInto(ID3D11DeviceContext* context, ID3D11RenderTargetView* targetView, ID3D11DepthStencilView* depthView,
        CaptureEntry entry, ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, RECT clip, uint targetWidth, uint targetHeight,
        ReadOnlySpan<RECT> covered)
    {
        var constants = new GlassConstants();
        FillShapes(ref constants, shapes, material.CornerExponent, out var boundsMin, out var boundsMax);
        var scissor = CompositeScissor(shapes, in material, clip, targetWidth, targetHeight);
        if (IsEmpty(scissor))
        {
            context->OMSetRenderTargets(1, &targetView, depthView);
            return;
        }

        FillMaterial(ref constants, material, entry, shapes, boundsMin, boundsMax);
        WriteConstants(context, glassConstantBuffer, constants);

        var viewportCount = (uint)MaxViewports;
        var viewports = stackalloc D3D11_VIEWPORT[MaxViewports];
        context->RSGetViewports(&viewportCount, viewports);
        var scissorCount = (uint)MaxViewports;
        var scissors = stackalloc RECT[MaxViewports];
        context->RSGetScissorRects(&scissorCount, scissors);

        BindCommonState(context);
        context->OMSetBlendState(premultipliedBlend, null, 0xFFFFFFFF);
        var constantBuffer = glassConstantBuffer;
        context->PSSetConstantBuffers(1, 1, &constantBuffer);
        context->PSSetShader(FrostComposite && IsFrostOnly(in constants) ? frostShader : glassShader, null, 0);
        context->OMSetRenderTargets(1, &targetView, depthView);
        var viewport = new D3D11_VIEWPORT
        {
            TopLeftX = 0f,
            TopLeftY = 0f,
            Width = targetWidth,
            Height = targetHeight,
            MinDepth = 0f,
            MaxDepth = 1f,
        };
        context->RSSetViewports(1, &viewport);

        var views = stackalloc ID3D11ShaderResourceView*[RimeSlots];
        views[0] = entry.CopyView;
        views[1] = entry.LevelViews[0];
        views[2] = entry.LevelViews[entry.Capture.BlurLevels - 1];
        var rimed = constants.Noise.Y > 0f;
        views[RimeSlot] = rimed ? RimeViewFor(in material) : null;
        views[RimeSlot + 1] = rimed ? (ID3D11ShaderResourceView*)material.RimeWipe : null;
        context->PSSetShaderResources(0, rimed ? (uint)RimeSlots : 3u, views);
        if (rimed)
        {
            var wrap = linearWrapSampler;
            context->PSSetSamplers(1, 1, &wrap);
        }

        if (InteriorSplit && TryInteriorRect(shapes, material, scissor, out var interior))
        {
            DrawAroundInterior(context, scissor, interior, covered);
        }
        else
        {
            DrawWithin(context, scissor);
        }

        PassClock?.PassEnded(GlassPass.Composite, 0, (uint)(scissor.right - scissor.left), (uint)(scissor.bottom - scissor.top));

        views[0] = null;
        views[1] = null;
        views[2] = null;
        views[RimeSlot] = null;
        views[RimeSlot + 1] = null;
        context->PSSetShaderResources(0, rimed ? (uint)RimeSlots : 3u, views);
        if (viewportCount > 0)
        {
            context->RSSetViewports(viewportCount, viewports);
        }

        if (scissorCount > 0)
        {
            context->RSSetScissorRects(scissorCount, scissors);
        }
    }

    /// <summary>
    /// The rect a later composite of these shapes writes with full opacity, in target pixels: its interior
    /// (<see cref="TryInteriorRect"/>) within its scissor, where the coverage and the opacity are both 1, so the composite
    /// replaces what is under it whole. False when the material is not fully opaque or the shapes have no interior.
    /// </summary>
    internal bool TryCoveredRect(ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, RECT clip, uint targetWidth, uint targetHeight, out RECT covered)
    {
        covered = default;
        return InteriorSplit && material.Opacity >= 1f && shapes.Length > 0 &&
               TryInteriorRect(shapes, material, CompositeScissor(shapes, in material, clip, targetWidth, targetHeight), out covered);
    }

    private static RECT CompositeScissor(ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, RECT clip, uint targetWidth, uint targetHeight)
    {
        UnionBounds(shapes, out var boundsMin, out var boundsMax);
        var reach = ScissorMargin + MathF.Max(material.MergeSmoothness, 0f);
        if (material.ShadowOpacity > 0f)
        {
            reach += MathF.Max(material.ShadowRadius, 0f) + MathF.Max(MathF.Abs(material.ShadowOffset.X), MathF.Abs(material.ShadowOffset.Y));
        }

        var scissor = new RECT(
            (int)MathF.Floor(Math.Clamp(boundsMin.X - reach, -CoordinateLimit, CoordinateLimit)),
            (int)MathF.Floor(Math.Clamp(boundsMin.Y - reach, -CoordinateLimit, CoordinateLimit)),
            (int)MathF.Ceiling(Math.Clamp(boundsMax.X + reach, -CoordinateLimit, CoordinateLimit)),
            (int)MathF.Ceiling(Math.Clamp(boundsMax.Y + reach, -CoordinateLimit, CoordinateLimit)));
        return Intersect(Intersect(scissor, clip), new RECT(0, 0, (int)targetWidth, (int)targetHeight));
    }

    // The interior less the covered rects, as rects that tile what is left: each covered rect splits every piece it
    // overlaps into the bands above and below it and the parts beside it, read from one buffer into the other so no
    // piece is overwritten before it is split. Past the buffer the interior draws whole.
    internal static int InteriorPieces(RECT interior, ReadOnlySpan<RECT> covered, Span<RECT> pieces)
    {
        Span<RECT> scratch = stackalloc RECT[pieces.Length];
        Span<RECT> split = stackalloc RECT[4];
        scoped Span<RECT> source = pieces;
        scoped Span<RECT> target = scratch;
        source[0] = interior;
        var count = 1;
        for (var coverIndex = 0; coverIndex < covered.Length; coverIndex++)
        {
            var cover = covered[coverIndex];
            var kept = 0;
            for (var pieceIndex = 0; pieceIndex < count; pieceIndex++)
            {
                var piece = source[pieceIndex];
                var overlap = Intersect(piece, cover);
                var parts = IsEmpty(overlap) ? Keep(piece, split) : Split(piece, overlap, split);
                if (kept + parts > target.Length)
                {
                    pieces[0] = interior;
                    return 1;
                }

                for (var part = 0; part < parts; part++)
                {
                    target[kept++] = split[part];
                }
            }

            count = kept;
            var swapped = source;
            source = target;
            target = swapped;
        }

        if (source != pieces)
        {
            source[..count].CopyTo(pieces);
        }

        return count;
    }

    private static int Keep(RECT piece, Span<RECT> split)
    {
        split[0] = piece;
        return 1;
    }

    private static int Split(RECT piece, RECT overlap, Span<RECT> split)
    {
        var count = 0;
        count = Append(split, count, new RECT(piece.left, piece.top, piece.right, overlap.top));
        count = Append(split, count, new RECT(piece.left, overlap.bottom, piece.right, piece.bottom));
        count = Append(split, count, new RECT(piece.left, overlap.top, overlap.left, overlap.bottom));
        return Append(split, count, new RECT(overlap.right, overlap.top, piece.right, overlap.bottom));
    }

    private static int Append(Span<RECT> split, int count, RECT rect)
    {
        if (IsEmpty(rect))
        {
            return count;
        }

        split[count] = rect;
        return count + 1;
    }

    // GlassFrostPS renders what GlassPS would for these constants: with no depth the rim samples where it stands, and
    // the lobes, the inner shadow, the glow, the lens and the flow warp all add or scale by zero.
    private static bool IsFrostOnly(in GlassConstants constants) =>
        constants.Rim.Y == 0f && constants.Film.Z == 0f && constants.Light.Z == 0f && constants.Glow.Z == 0f &&
        constants.Motion.Y == 0f && constants.Motion.W == 0f;

    // Inset by the larger of the corner radius and the bezel plus a pixel, every pixel centre of the rect lies clear of
    // the corners of a lone filled shape and a pixel and a half deeper than its bezel, where the composite's coverage is
    // 1, its shadow and rim terms are skipped and its refraction offset is 0: what GlassInteriorPS draws.
    internal static bool TryInteriorRect(ReadOnlySpan<GlassShape> shapes, in GlassMaterial material, RECT scissor, out RECT interior)
    {
        interior = default;
        if (shapes.Length != 1 || shapes[0].IsRing)
        {
            return false;
        }

        var shape = shapes[0];
        var halfSize = Vector2.Max(shape.HalfSize, Vector2.Zero);
        var radius = Math.Clamp(shape.Radius, 0f, MathF.Min(halfSize.X, halfSize.Y));
        var reach = halfSize - new Vector2(MathF.Max(radius, EffectiveBezel(in material, shapes)) + InteriorMargin);
        var min = shape.Center - reach;
        var max = shape.Center + reach;
        if (!(min.X < max.X && min.Y < max.Y))
        {
            return false;
        }

        interior = Intersect(scissor, new RECT(
            (int)MathF.Ceiling(Math.Clamp(min.X, -CoordinateLimit, CoordinateLimit)),
            (int)MathF.Ceiling(Math.Clamp(min.Y, -CoordinateLimit, CoordinateLimit)),
            (int)MathF.Floor(Math.Clamp(max.X, -CoordinateLimit, CoordinateLimit)),
            (int)MathF.Floor(Math.Clamp(max.Y, -CoordinateLimit, CoordinateLimit))));
        return !IsEmpty(interior) && (long)(interior.right - interior.left) * (interior.bottom - interior.top) >= MinimumInteriorPixels;
    }

    private static void DrawWithin(ID3D11DeviceContext* context, RECT region)
    {
        if (IsEmpty(region))
        {
            return;
        }

        context->RSSetScissorRects(1, &region);
        context->Draw(3, 0);
    }

    // The bound composite over the four bands between the scissor and the interior, then GlassInteriorPS over the
    // interior less the covered rects: the rects tile the scissor less what later glass replaces, so every pixel left
    // blends exactly once.
    private void DrawAroundInterior(ID3D11DeviceContext* context, RECT scissor, RECT interior, ReadOnlySpan<RECT> covered)
    {
        DrawWithin(context, new RECT(scissor.left, scissor.top, scissor.right, interior.top));
        DrawWithin(context, new RECT(scissor.left, interior.bottom, scissor.right, scissor.bottom));
        DrawWithin(context, new RECT(scissor.left, interior.top, interior.left, interior.bottom));
        DrawWithin(context, new RECT(interior.right, interior.top, scissor.right, interior.bottom));
        context->PSSetShader(interiorShader, null, 0);
        Span<RECT> pieces = stackalloc RECT[MaxInteriorPieces];
        var count = InteriorPieces(interior, covered, pieces);
        for (var piece = 0; piece < count; piece++)
        {
            DrawWithin(context, pieces[piece]);
        }
    }

    private static void FillShapes(ref GlassConstants constants, ReadOnlySpan<GlassShape> shapes, float cornerExponent,
        out Vector2 boundsMin, out Vector2 boundsMax)
    {
        UnionBounds(shapes, out boundsMin, out boundsMax);
        var exponentOrCircle = MathF.Max(cornerExponent, CornerCurve.CircularExponent);
        for (var index = 0; index < GlassMaterial.MaxShapes; index++)
        {
            var shape = shapes[Math.Min(index, shapes.Length - 1)];
            var halfSize = Vector2.Max(shape.HalfSize, Vector2.Zero);
            var shortHalf = MathF.Min(halfSize.X, halfSize.Y);
            var radius = Math.Clamp(shape.Radius, 0f, shortHalf);
            var exponent = radius >= shortHalf - 0.5f ? CornerCurve.CircularExponent : exponentOrCircle;
            var standInRadius = MathF.Min(radius * StandInRadiusScale, shortHalf);
            var thickness = shape.IsRing ? shape.Thickness : 0f;
            constants.SetShape(index, new Vector4(shape.Center.X, shape.Center.Y, halfSize.X, halfSize.Y),
                new Vector4(radius, exponent, standInRadius, thickness));
        }
    }

    private void FillMaterial(ref GlassConstants constants, in GlassMaterial material, CaptureEntry entry, ReadOnlySpan<GlassShape> shapes, Vector2 boundsMin, Vector2 boundsMax)
    {
        var shapeCount = shapes.Length;
        var capture = entry.Capture;
        var levels = capture.BlurLevels;
        constants.UnionBounds = new Vector4(boundsMin.X, boundsMin.Y, boundsMax.X, boundsMax.Y);
        constants.SharpSize = new Vector4(capture.Width, capture.Height, 1f / entry.BucketWidth, 1f / entry.BucketHeight);
        constants.BlurredSize = new Vector4(UsedAtLevel(capture.Width, 1), UsedAtLevel(capture.Height, 1),
            1f / AllocatedAtLevel(entry.BucketWidth, 1), 1f / AllocatedAtLevel(entry.BucketHeight, 1));
        constants.CoarseSize = new Vector4(UsedAtLevel(capture.Width, levels), UsedAtLevel(capture.Height, levels),
            1f / AllocatedAtLevel(entry.BucketWidth, levels), 1f / AllocatedAtLevel(entry.BucketHeight, levels));
        constants.Capture = new Vector4(capture.Region.left, capture.Region.top, 0.5f, 1f / (1 << levels));
        constants.Scene = new Vector4(shapeCount, MathF.Max(material.MergeSmoothness, 0f), material.LightAppearance ? 1f : 0f, Math.Clamp(material.Opacity, 0f, 1f));
        constants.Rim = new Vector4(EffectiveBezel(in material, shapes), MathF.Max(material.Depth, 0f), Math.Clamp(material.RimProfile, 0f, 1f),
            MathF.Max(material.RefractiveIndex, 1.0001f));
        constants.Frosting = new Vector4(MathF.Max(material.Dispersion, 0f), Math.Clamp(material.Frost, 0f, 1f),
            Math.Clamp(material.RimFrostRelief, 0f, 1f), MathF.Max(material.Saturation, 0f));
        constants.TintColor = new Vector4(material.Tint.R, material.Tint.G, material.Tint.B, Math.Clamp(material.TintAmount, 0f, 1f));
        constants.Film = new Vector4(Math.Clamp(material.Lift, -1f, 1f), MathF.Max(material.AdaptiveTint, 0f),
            MathF.Max(material.Specular, 0f), MathF.Max(material.RimWidth, 0f));
        var lightDirection = material.LightDirection.LengthSquared() > 1e-6f ? Vector2.Normalize(material.LightDirection) : DefaultLightDirection;
        constants.Light = new Vector4(lightDirection.X, lightDirection.Y, Math.Clamp(material.InnerShadow, 0f, 1f),
            MathF.Max(material.EdgeLineStrength, 0f));
        constants.Shadow = new Vector4(Math.Clamp(material.ShadowOpacity, 0f, 1f), MathF.Max(material.ShadowRadius, 0f),
            material.ShadowOffset.X, material.ShadowOffset.Y);
        constants.Glow = new Vector4(material.GlowPoint.X, material.GlowPoint.Y, MathF.Max(material.GlowAmount, 0f), MathF.Max(material.GlowRadius, 0f));
        var flowWarp = material.FlowWarp > 0f ? material.FlowWarp : MathF.Abs(FlowWarp);
        var lens = material.Lens > 0f ? material.Lens : MathF.Max(Lens, 0f);
        constants.Motion = new Vector4(MathF.Max(material.EdgeLineWidth, 0f), flowWarp, FlowTime, lens);
        var iceView = RimeViewFor(in material);
        var iceSize = iceView == null ? Vector2.Zero : SizeOf(iceView);
        var rime = iceSize.X > 0f && iceSize.Y > 0f && float.IsFinite(material.Rime) ? Math.Clamp(material.Rime, 0f, 1f) : 0f;
        var texel = material.RimeScale > 0f && float.IsFinite(material.RimeScale) ? material.RimeScale : 1f;
        constants.Noise = new Vector4(float.IsFinite(material.Grain) ? Math.Clamp(material.Grain, 0f, 1f) : 0f, rime,
            rime > 0f ? 1f / (texel * iceSize.X) : 0f, rime > 0f ? 1f / (texel * iceSize.Y) : 0f);
        constants.Ice = rime > 0f
            ? new Vector4(float.IsFinite(material.RimeRefraction) ? MathF.Max(material.RimeRefraction, 0f) : 0f, material.RimeWipe != 0 ? 1f : 0f, 0f, 0f)
            : Vector4.Zero;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BlurConstants
    {
        public Vector4 Source;
        public Vector4 Mapping;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GlassConstants
    {
        public Vector4 Shape0;
        public Vector4 Shape1;
        public Vector4 Shape2;
        public Vector4 Shape3;
        public Vector4 Curve0;
        public Vector4 Curve1;
        public Vector4 Curve2;
        public Vector4 Curve3;
        public Vector4 UnionBounds;
        public Vector4 SharpSize;
        public Vector4 BlurredSize;
        public Vector4 CoarseSize;
        public Vector4 Capture;
        public Vector4 Scene;
        public Vector4 Rim;
        public Vector4 Frosting;
        public Vector4 TintColor;
        public Vector4 Film;
        public Vector4 Light;
        public Vector4 Shadow;
        public Vector4 Glow;
        public Vector4 Motion;
        public Vector4 Noise;
        public Vector4 Ice;

        public void SetShape(int index, Vector4 bounds, Vector4 curve)
        {
            switch (index)
            {
                case 0:
                    Shape0 = bounds;
                    Curve0 = curve;
                    break;
                case 1:
                    Shape1 = bounds;
                    Curve1 = curve;
                    break;
                case 2:
                    Shape2 = bounds;
                    Curve2 = curve;
                    break;
                default:
                    Shape3 = bounds;
                    Curve3 = curve;
                    break;
            }
        }
    }

    private sealed class CaptureEntry
    {
        public readonly BackdropCapture Capture = new();
        public readonly ID3D11Texture2D*[] Levels = new ID3D11Texture2D*[MaxBlurLevels];
        public readonly ID3D11ShaderResourceView*[] LevelViews = new ID3D11ShaderResourceView*[MaxBlurLevels];
        public readonly ID3D11RenderTargetView*[] LevelTargets = new ID3D11RenderTargetView*[MaxBlurLevels];
        public ID3D11Texture2D* Copy;
        public ID3D11ShaderResourceView* CopyView;
        public uint BucketWidth;
        public uint BucketHeight;
        public DXGI_FORMAT Format;
        public bool InUse;
        public long Bytes;

        public long Area => (long)BucketWidth * BucketHeight;

        public void ReleaseTextures()
        {
            for (var level = 0; level < MaxBlurLevels; level++)
            {
                Release(ref LevelTargets[level]);
                Release(ref LevelViews[level]);
                Release(ref Levels[level]);
            }

            Release(ref CopyView);
            Release(ref Copy);
            BucketWidth = 0;
            BucketHeight = 0;
            Bytes = 0;
        }
    }
}
