using System;
using Glasswork.Backend.Effects;
using TerraFX.Interop.DirectX;
using TerraFX.Interop.Windows;

namespace Glasswork.Backend;

public sealed unsafe partial class GlassLayer
{
    private ID3D11Texture2D* noiseTexture;
    private ID3D11ShaderResourceView* noiseView;
    private bool noiseFailed;

    /// <summary>
    /// A tileable 64 pixel noise tile made on the layer's device, as an ImGui texture id (its shader resource view), for
    /// <see cref="Paint.Grain"/>: light and dark specks of blue-ish noise from a fixed seed, generated in code. 0 before
    /// the device is set; <see cref="ReleaseResources"/> releases it and the next <see cref="BeginFrame"/> makes it
    /// again, and <see cref="Dispose"/> releases it for good.
    /// </summary>
    public nint NoiseTexture => (nint)noiseView;

    private void EnsureNoise()
    {
        if (noiseView != null || noiseFailed || device == null || disposed)
        {
            return;
        }

        try
        {
            CreateNoise();
        }
        catch (Exception exception)
        {
            noiseFailed = true;
            ReleaseNoise();
            log?.Invoke("Grain is off: the noise texture could not be created.", exception);
        }
    }

    private void CreateNoise()
    {
        Span<byte> pixels = stackalloc byte[GrainTile.ByteCount];
        GrainTile.Pixels(pixels);
        var description = new D3D11_TEXTURE2D_DESC
        {
            Width = GrainTile.Size,
            Height = GrainTile.Size,
            MipLevels = 1,
            ArraySize = 1,
            Format = DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM,
            SampleDesc = new DXGI_SAMPLE_DESC { Count = 1, Quality = 0 },
            Usage = D3D11_USAGE.D3D11_USAGE_IMMUTABLE,
            BindFlags = (uint)D3D11_BIND_FLAG.D3D11_BIND_SHADER_RESOURCE,
        };
        fixed (byte* data = pixels)
        {
            var initial = new D3D11_SUBRESOURCE_DATA { pSysMem = data, SysMemPitch = GrainTile.RowBytes };
            ID3D11Texture2D* texture = null;
            ThrowIfFailed(device->CreateTexture2D(&description, &initial, &texture), "the noise texture");
            noiseTexture = texture;
        }

        ID3D11ShaderResourceView* view = null;
        ThrowIfFailed(device->CreateShaderResourceView((ID3D11Resource*)noiseTexture, null, &view), "the noise texture's view");
        noiseView = view;
    }

    private void ReleaseNoise()
    {
        if (noiseView != null)
        {
            noiseView->Release();
            noiseView = null;
        }

        if (noiseTexture != null)
        {
            noiseTexture->Release();
            noiseTexture = null;
        }
    }

    private static void ThrowIfFailed(HRESULT result, string what)
    {
        if (result.FAILED)
        {
            throw new InvalidOperationException($"Direct3D could not create {what} (0x{result.Value:X8}).");
        }
    }
}
