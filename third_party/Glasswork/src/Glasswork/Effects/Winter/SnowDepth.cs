namespace Glasswork.Effects;

/// <summary>How far from the eye a flake falls, which sets its size, speed, brightness and how hard the wind takes it.</summary>
public enum SnowDepth : byte
{
    /// <summary>Tiny, slow and dim specks far behind, the most of them; drawn behind content.</summary>
    Far = 0,

    /// <summary>Crystals near enough to see their shape, drifting with the wind; drawn behind content.</summary>
    Mid = 1,

    /// <summary>A few large, soft, out-of-focus discs passing close to the eye, fast and pushed hardest by gusts; drawn in front of content.</summary>
    Near = 2,
}
