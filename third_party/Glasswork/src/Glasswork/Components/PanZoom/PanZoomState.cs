using System.Numerics;

namespace Glasswork.Components;

/// <summary>Where a <see cref="PanZoom"/> viewport looks. The caller keeps one per viewport and passes it by reference every frame. A <c>default</c> state is a usable one: zoom 1, between 1 and 4, with the content's top-left corner in the viewport's.</summary>
public struct PanZoomState
{
    /// <summary>The zoom a state reads as until set.</summary>
    public const float DefaultZoom = 1f;

    /// <summary>The lowest zoom a state allows until set.</summary>
    public const float DefaultMinZoom = 1f;

    /// <summary>The highest zoom a state allows until set.</summary>
    public const float DefaultMaxZoom = 4f;

    private float zoom;
    private float minZoom;
    private float maxZoom;

    /// <summary>The content point under the viewport's top-left corner, in content units at zoom 1: a larger offset moves the content up and left, and it goes negative when the content is smaller than the viewport and centred in it.</summary>
    public Vector2 Offset;

    internal Vector2 RawOffset;

    internal Vector2 Velocity;

    /// <summary>The magnification; zero or less reads as <see cref="DefaultZoom"/>.</summary>
    public float Zoom
    {
        readonly get => zoom > 0f ? zoom : DefaultZoom;
        set => zoom = value;
    }

    /// <summary>The lowest zoom the wheel reaches; zero or less reads as <see cref="DefaultMinZoom"/>.</summary>
    public float MinZoom
    {
        readonly get => minZoom > 0f ? minZoom : DefaultMinZoom;
        set => minZoom = value;
    }

    /// <summary>The highest zoom the wheel reaches; zero or less reads as <see cref="DefaultMaxZoom"/>.</summary>
    public float MaxZoom
    {
        readonly get => maxZoom > 0f ? maxZoom : DefaultMaxZoom;
        set => maxZoom = value;
    }
}
