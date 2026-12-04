using System.Numerics;
using Dalamud.Interface.Textures;
using Dalamud.Plugin.Services;
using Glasswork.Backend;

namespace Glasswork.Dalamud;

/// <summary>
/// Game icons by id, as texture handles <see cref="Gw.Image"/> draws: <see cref="GlassworkHost.Icons"/>. Each icon is
/// looked up once through Dalamud's texture provider and its shared texture kept, so asking for it every frame costs a
/// table lookup and allocates nothing; the handle is that frame's wrap's, never cached across frames. Icons nobody asks
/// for in twenty seconds are let go, and Dalamud frees their textures in its own time. Call it on the draw thread.
/// </summary>
public sealed class GameIcons
{
    private const double KeepSeconds = 20d;

    private readonly ITextureProvider textures;
    private readonly IconCache<ISharedImmediateTexture> cache = new(KeepSeconds);

    internal GameIcons(ITextureProvider textures)
    {
        this.textures = textures;
    }

    /// <summary>
    /// The texture handle of icon <paramref name="iconId"/> (the high quality variant with
    /// <paramref name="highQuality"/>, or the normal one when the icon has none), or 0 while it loads, when the game has
    /// no such icon, and for icon 0.
    /// </summary>
    public nint Get(uint iconId, bool highQuality = false) => TryGet(iconId, out var texture, out _, highQuality) ? texture : 0;

    /// <summary>True with the texture handle and its size in pixels once icon <paramref name="iconId"/> has loaded; false while it loads or when the game has no such icon.</summary>
    public bool TryGet(uint iconId, out nint texture, out Vector2 size, bool highQuality = false)
    {
        texture = 0;
        size = Vector2.Zero;
        if (iconId == 0)
        {
            return false;
        }

        var now = Frame.Time;
        cache.Sweep(now);
        var key = IconCache<ISharedImmediateTexture>.Key(iconId, highQuality);
        if (!cache.TryGet(key, now, out var shared))
        {
            shared = Lookup(iconId, highQuality);
            cache.Add(key, shared, now);
        }

        if (shared == null || !shared.TryGetWrap(out var wrap, out _) || wrap == null)
        {
            return false;
        }

        texture = (nint)wrap.Handle.Handle;
        size = wrap.Size;
        return texture != 0;
    }

    internal void Clear() => cache.Clear();

    private ISharedImmediateTexture? Lookup(uint iconId, bool highQuality)
    {
        var lookup = new GameIconLookup(iconId, highQuality);
        if (textures.TryGetFromGameIcon(in lookup, out var shared))
        {
            return shared;
        }

        if (!highQuality)
        {
            return null;
        }

        var normal = new GameIconLookup(iconId);
        return textures.TryGetFromGameIcon(in normal, out shared) ? shared : null;
    }
}
