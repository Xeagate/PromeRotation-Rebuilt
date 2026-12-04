using System;
using Glasswork.Effects;
using TerraFX.Interop.DirectX;

namespace Glasswork.Backend;

/// <summary>
/// A frost field's cover uploaded as a small texture on a glass layer's device, one texel per node, for
/// <see cref="Glasswork.Glass.GlassMaterial.RimeWipe"/>: the glass keeps its ice where the field is frosted and clears it
/// where the field was wiped, and the ice grows back as the field does. Upload it once a frame after the field has
/// grown and been wiped; the texture is rewritten in place (a dynamic texture mapped with discard) and remade only
/// when the grid's size changes. Draw thread only; dispose it before the layer.
/// </summary>
public sealed unsafe class FrostMask : IDisposable
{
    private const byte White = 255;

    private readonly GlassLayer layer;
    private ID3D11Texture2D* texture;
    private ID3D11ShaderResourceView* view;
    private ID3D11Device* madeOn;
    private int columns;
    private int rows;
    private bool disposed;

    /// <summary>Creates a mask that lives on <paramref name="layer"/>'s device; nothing is made until the first <see cref="Upload"/>.</summary>
    public FrostMask(GlassLayer layer)
    {
        ArgumentNullException.ThrowIfNull(layer);
        this.layer = layer;
    }

    /// <summary>The mask as an ImGui texture id (its shader resource view), or 0 before an upload succeeded.</summary>
    public nint Texture => (nint)view;

    /// <summary>
    /// Writes <paramref name="field"/>'s cover into the mask, white texels whose alpha is the cover, and returns the
    /// texture id to set as the material's <c>RimeWipe</c>; 0 while the layer has no device or the texture could not
    /// be made.
    /// </summary>
    public nint Upload(FrostField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        var device = layer.Device;
        var context = layer.Context;
        if (disposed || device == null || context == null)
        {
            return 0;
        }

        if (view == null || madeOn != device || columns != field.Columns || rows != field.Rows)
        {
            Release();
            if (!Create(device, field.Columns, field.Rows))
            {
                return 0;
            }
        }

        D3D11_MAPPED_SUBRESOURCE mapped;
        if (context->Map((ID3D11Resource*)texture, 0, D3D11_MAP.D3D11_MAP_WRITE_DISCARD, 0, &mapped).FAILED)
        {
            return 0;
        }

        var cover = field.Cover;
        for (var row = 0; row < rows; row++)
        {
            var line = (byte*)mapped.pData + row * mapped.RowPitch;
            for (var column = 0; column < columns; column++)
            {
                var texel = line + column * 4;
                texel[0] = White;
                texel[1] = White;
                texel[2] = White;
                texel[3] = (byte)(Math.Clamp(cover[row * columns + column], 0f, 1f) * White + 0.5f);
            }
        }

        context->Unmap((ID3D11Resource*)texture, 0);
        return (nint)view;
    }

    /// <summary>Releases the texture; a material still pointing at it must not draw after this.</summary>
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        Release();
    }

    private bool Create(ID3D11Device* device, int width, int height)
    {
        var description = new D3D11_TEXTURE2D_DESC
        {
            Width = (uint)width,
            Height = (uint)height,
            MipLevels = 1,
            ArraySize = 1,
            Format = DXGI_FORMAT.DXGI_FORMAT_R8G8B8A8_UNORM,
            SampleDesc = new DXGI_SAMPLE_DESC { Count = 1, Quality = 0 },
            Usage = D3D11_USAGE.D3D11_USAGE_DYNAMIC,
            BindFlags = (uint)D3D11_BIND_FLAG.D3D11_BIND_SHADER_RESOURCE,
            CPUAccessFlags = (uint)D3D11_CPU_ACCESS_FLAG.D3D11_CPU_ACCESS_WRITE,
        };
        ID3D11Texture2D* created = null;
        if (device->CreateTexture2D(&description, null, &created).FAILED)
        {
            return false;
        }

        ID3D11ShaderResourceView* createdView = null;
        if (device->CreateShaderResourceView((ID3D11Resource*)created, null, &createdView).FAILED)
        {
            created->Release();
            return false;
        }

        texture = created;
        view = createdView;
        madeOn = device;
        columns = width;
        rows = height;
        return true;
    }

    private void Release()
    {
        if (view != null)
        {
            view->Release();
            view = null;
        }

        if (texture != null)
        {
            texture->Release();
            texture = null;
        }

        madeOn = null;
    }
}
