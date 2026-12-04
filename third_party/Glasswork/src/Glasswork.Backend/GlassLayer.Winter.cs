using System;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend.Effects;
using Glasswork.Effects;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.Windows.Windows;

namespace Glasswork.Backend;

public sealed unsafe partial class GlassLayer
{
    private ID3D11Texture2D* atlasTexture;
    private ID3D11ShaderResourceView* atlasView;
    private ID3D11Texture2D* rimeTexture;
    private ID3D11ShaderResourceView* rimeView;
    private ID3D11BlendState* additiveBlend;
    private D3D11_RENDER_TARGET_BLEND_DESC additiveFrom;
    private bool atlasWanted;
    private bool atlasWait;
    private bool rimeWanted;
    private bool winterFailed;

    /// <summary>
    /// The snow atlas (<see cref="SnowAtlas"/>) on the layer's device, as an ImGui texture id (its shader resource
    /// view), or 0 until it is ready. Reading it asks for it: the crystals grow once per process off the draw thread,
    /// the next <see cref="BeginFrame"/> after they finish uploads them, and the winter painters draw soft dots until
    /// then. <see cref="ReleaseResources"/> releases it and the next frame uploads it again.
    /// </summary>
    public nint WinterAtlas
    {
        get
        {
            atlasWanted = true;
            return (nint)atlasView;
        }
    }

    /// <summary>
    /// The generated rime, a 128 pixel tile of feathered ice that repeats without a seam, as an ImGui texture id: what
    /// <see cref="Glasswork.Glass.GlassMaterial.Rime"/> samples when a material has no texture of its own, and what
    /// <see cref="Paint.Rime"/> tiles where glass cannot draw. 0 until the next <see cref="BeginFrame"/> after the first
    /// read, which asks for it.
    /// </summary>
    public nint RimeTexture
    {
        get
        {
            rimeWanted = true;
            return (nint)rimeView;
        }
    }

    /// <summary>
    /// On by default: <see cref="BeginAdditive"/> records the blend that makes lights add to what is behind them. Turn
    /// it off in a host whose renderer skips ImGui draw callbacks (a headless preview that ignores them), so every light
    /// takes its tuned alpha path instead of drawing the additive colours with plain blending, which reads grey.
    /// </summary>
    public bool AdditiveLight { get; set; } = true;

    internal ID3D11Device* Device => device;

    internal ID3D11DeviceContext* Context => context;

    internal static nint AdditiveCallbackAddress => (nint)(delegate* unmanaged<ImDrawListPtr, ImDrawCmdPtr, void>)&AdditiveCallback;

    /// <summary>
    /// Starts additive light in <paramref name="drawList"/>: everything drawn into it until <see cref="EndAdditive"/>
    /// adds its colour times its alpha to what is behind, so lights bloom toward white where they overlap instead of
    /// averaging toward grey. It records a draw callback that swaps the renderer's blend for one with the same source
    /// factor and a destination of one, so it works whether the renderer blends straight or premultiplied colour.
    /// Returns false, recording nothing, while the layer has no device, has faulted or is disposed, or
    /// <see cref="AdditiveLight"/> is off: draw with plain alpha then.
    /// </summary>
    public bool BeginAdditive(ImDrawListPtr drawList)
    {
        if (!AdditiveLight || disposed || faulted || device == null || context == null || drawList.IsNull)
        {
            return false;
        }

        var callback = (delegate*<ImDrawListPtr, ImDrawCmdPtr, void>)(delegate* unmanaged<ImDrawListPtr, ImDrawCmdPtr, void>)&AdditiveCallback;
        ImGui.AddCallback(drawList, callback, state);
        return true;
    }

    /// <summary>Ends additive light in <paramref name="drawList"/>: records a render state reset, so what is drawn after blends as before. Call it once for every <see cref="BeginAdditive"/> that returned true.</summary>
    public void EndAdditive(ImDrawListPtr drawList)
    {
        if (drawList.IsNull)
        {
            return;
        }

        ImGui.AddCallback(drawList, ImDrawCallbackEnum.ResetRenderState);
    }

    internal void WaitForWinterAtlas() => atlasWait = true;

    private void DrawRimeFallback(ImDrawListPtr drawList, ReadOnlySpan<Glasswork.Glass.GlassShape> shapes, in Glasswork.Glass.GlassMaterial material) =>
        RimeSprite.OverFallback(drawList, shapes, in material, (nint)rimeView);

    [UnmanagedCallersOnly]
    private static void AdditiveCallback(ImDrawListPtr drawList, ImDrawCmdPtr command)
    {
        try
        {
            var layerState = (GlassLayerState*)command.UserCallbackData;
            if (layerState == null || layerState->Disposed != 0)
            {
                return;
            }

            if (GCHandle.FromIntPtr(layerState->LayerHandle).Target is GlassLayer layer)
            {
                layer.ApplyAdditive();
            }
        }
        catch (Exception)
        {
        }
    }

    // Reads the blend the renderer bound and binds one like it whose destination factor is one: a renderer that blends
    // straight colour (source alpha) then adds colour times alpha, and one that blends premultiplied colour (source one)
    // adds the premultiplied colour, the same light either way. The derived state is kept until the renderer's changes.
    internal void ApplyAdditive()
    {
        if (disposed || device == null || context == null)
        {
            return;
        }

        ID3D11BlendState* current = null;
        var factor = stackalloc float[4];
        uint mask;
        context->OMGetBlendState(&current, factor, &mask);
        var description = new D3D11_BLEND_DESC();
        if (current != null)
        {
            current->GetDesc(&description);
            current->Release();
        }
        else
        {
            description.RenderTarget[0] = new D3D11_RENDER_TARGET_BLEND_DESC
            {
                SrcBlend = D3D11_BLEND.D3D11_BLEND_SRC_ALPHA,
                DestBlend = D3D11_BLEND.D3D11_BLEND_INV_SRC_ALPHA,
                BlendOp = D3D11_BLEND_OP.D3D11_BLEND_OP_ADD,
                SrcBlendAlpha = D3D11_BLEND.D3D11_BLEND_ONE,
                DestBlendAlpha = D3D11_BLEND.D3D11_BLEND_INV_SRC_ALPHA,
                BlendOpAlpha = D3D11_BLEND_OP.D3D11_BLEND_OP_ADD,
                RenderTargetWriteMask = (byte)D3D11_COLOR_WRITE_ENABLE.D3D11_COLOR_WRITE_ENABLE_ALL,
            };
        }

        var target = description.RenderTarget[0];
        if (additiveBlend == null || !SameBlend(in target, in additiveFrom))
        {
            ReleaseAdditive();
            additiveFrom = target;
            var additive = description;
            additive.IndependentBlendEnable = FALSE;
            ref var first = ref additive.RenderTarget[0];
            if (first.BlendEnable == FALSE)
            {
                first.SrcBlend = D3D11_BLEND.D3D11_BLEND_SRC_ALPHA;
                first.SrcBlendAlpha = D3D11_BLEND.D3D11_BLEND_ONE;
                first.DestBlendAlpha = D3D11_BLEND.D3D11_BLEND_INV_SRC_ALPHA;
                first.BlendOpAlpha = D3D11_BLEND_OP.D3D11_BLEND_OP_ADD;
            }

            first.BlendEnable = TRUE;
            first.DestBlend = D3D11_BLEND.D3D11_BLEND_ONE;
            first.BlendOp = D3D11_BLEND_OP.D3D11_BLEND_OP_ADD;
            ID3D11BlendState* created = null;
            if (device->CreateBlendState(&additive, &created).FAILED)
            {
                return;
            }

            additiveBlend = created;
        }

        context->OMSetBlendState(additiveBlend, factor, mask);
    }

    private static bool SameBlend(in D3D11_RENDER_TARGET_BLEND_DESC first, in D3D11_RENDER_TARGET_BLEND_DESC second) =>
        first.BlendEnable == second.BlendEnable && first.SrcBlend == second.SrcBlend && first.DestBlend == second.DestBlend &&
        first.BlendOp == second.BlendOp && first.SrcBlendAlpha == second.SrcBlendAlpha && first.DestBlendAlpha == second.DestBlendAlpha &&
        first.BlendOpAlpha == second.BlendOpAlpha && first.RenderTargetWriteMask == second.RenderTargetWriteMask;

    private void EnsureWinter()
    {
        if (winterFailed || device == null || disposed)
        {
            return;
        }

        try
        {
            if (atlasWanted && atlasView == null)
            {
                var pixels = atlasWait ? WinterAtlasPixels.Wait() : WinterAtlasPixels.TryGet();
                if (pixels != null)
                {
                    atlasView = CreateTexture(pixels, SnowAtlas.Size, SnowAtlas.Size * SnowAtlas.BytesPerPixel, out atlasTexture, "the snow atlas");
                }
            }

            if (rimeWanted && rimeView == null)
            {
                var pixels = new byte[RimeTile.ByteCount];
                RimeTile.Pixels(pixels);
                rimeView = CreateTexture(pixels, RimeTile.Size, RimeTile.RowBytes, out rimeTexture, "the rime texture");
            }

            if (renderer != null)
            {
                renderer.RimeTexture = (nint)rimeView;
            }
        }
        catch (Exception exception)
        {
            winterFailed = true;
            ReleaseWinter();
            log?.Invoke("Snow crystals and rime are off: their textures could not be created.", exception);
        }
    }

    private ID3D11ShaderResourceView* CreateTexture(byte[] pixels, int size, int rowBytes, out ID3D11Texture2D* texture, string what)
    {
        var description = new D3D11_TEXTURE2D_DESC
        {
            Width = (uint)size,
            Height = (uint)size,
            MipLevels = 1,
            ArraySize = 1,
            Format = DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM,
            SampleDesc = new DXGI_SAMPLE_DESC { Count = 1, Quality = 0 },
            Usage = D3D11_USAGE.D3D11_USAGE_IMMUTABLE,
            BindFlags = (uint)D3D11_BIND_FLAG.D3D11_BIND_SHADER_RESOURCE,
        };
        ID3D11Texture2D* created = null;
        fixed (byte* data = pixels)
        {
            var initial = new D3D11_SUBRESOURCE_DATA { pSysMem = data, SysMemPitch = (uint)rowBytes };
            ThrowIfFailed(device->CreateTexture2D(&description, &initial, &created), what);
        }

        ID3D11ShaderResourceView* view = null;
        var result = device->CreateShaderResourceView((ID3D11Resource*)created, null, &view);
        if (result.FAILED)
        {
            created->Release();
            ThrowIfFailed(result, what + "'s view");
        }

        texture = created;
        return view;
    }

    private void ReleaseWinter()
    {
        if (renderer != null)
        {
            renderer.RimeTexture = 0;
        }

        Release(ref atlasView);
        Release(ref atlasTexture);
        Release(ref rimeView);
        Release(ref rimeTexture);
        ReleaseAdditive();
    }

    private void ReleaseAdditive()
    {
        if (additiveBlend != null)
        {
            additiveBlend->Release();
            additiveBlend = null;
        }
    }

    private static void Release<T>(ref T* resource)
        where T : unmanaged
    {
        if (resource != null)
        {
            ((IUnknown*)resource)->Release();
            resource = null;
        }
    }
}
