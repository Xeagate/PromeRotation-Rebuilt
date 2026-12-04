using TerraFX.Interop.Windows;

namespace Glasswork.Glass;

/// <summary>
/// A pooled copy of a region of the render target and its blur chain, shared by every composite that reads it. Owned
/// by the renderer's pool: get one from <see cref="GlassRenderer.BeginCapture"/>, hand it back with
/// <see cref="GlassRenderer.EndCapture"/>.
/// </summary>
public sealed class BackdropCapture
{
    internal BackdropCapture()
    {
    }

    /// <summary>The copied region in target pixels.</summary>
    public RECT Region { get; internal set; }

    /// <summary>Width of the copied region.</summary>
    public uint Width { get; internal set; }

    /// <summary>Height of the copied region.</summary>
    public uint Height { get; internal set; }

    /// <summary>Texture memory this capture holds.</summary>
    public long Bytes { get; internal set; }

    /// <summary>How many dual Kawase levels the blur chain ran for this capture.</summary>
    public int BlurLevels { get; internal set; }

    /// <summary>True between <see cref="GlassRenderer.BeginCapture"/> and <see cref="GlassRenderer.EndCapture"/>.</summary>
    public bool IsLive { get; internal set; }

    internal int PoolIndex { get; set; } = -1;
}
