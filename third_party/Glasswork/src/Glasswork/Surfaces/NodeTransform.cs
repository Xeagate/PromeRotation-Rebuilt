using System.Numerics;

namespace Glasswork.Surfaces;

internal readonly struct NodeTransform
{
    public static readonly NodeTransform Identity = new(1f, Vector2.Zero, 1f);

    public NodeTransform(float scale, Vector2 translate, float opacity)
    {
        Scale = scale;
        Translate = translate;
        Opacity = opacity;
    }

    public float Scale { get; }

    public Vector2 Translate { get; }

    public float Opacity { get; }

    public Vector2 Apply(Vector2 point) => point * Scale + Translate;

    public Rect Apply(Rect rect) => new(Apply(rect.Min), Apply(rect.Max));

    public NodeTransform Then(float scale, Vector2 center, Vector2 offset, float opacity) =>
        new(Scale * scale, Translate * scale + center * (1f - scale) + offset, Opacity * opacity);
}
