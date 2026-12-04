namespace Glasswork.Surfaces;

public sealed partial class Surface
{
    // A glow and a mesh gradient sit between a node's shadow and its fill. Under increased contrast the glow is left out
    // and the mesh gives way to the Look's background; under reduced motion both ops carry time 0, so the painter draws
    // the glow steady and the field at its first frame.
    private void EmitAmbient(Rect rect, ref BoxStyle style, Corners radius, CornerStyle cornerStyle, float opacity)
    {
        var time = Look.ReduceMotion ? 0.0 : Time;
        if (style.Glow.Intensity > 0f && !Look.IncreaseContrast)
        {
            var color = (style.Glow.Color.IsVisible ? style.Glow.Color : Look.Accent).MultiplyAlpha(opacity);
            if (color.IsVisible)
            {
                var glow = Shape(DrawOpKind.Glow, rect, radius, cornerStyle, color);
                glow.Glow = style.Glow;
                glow.Time = time;
                Append(in glow);
            }
        }

        if (style.Mesh is not { } mesh || !(opacity > 0f))
        {
            return;
        }

        if (Look.IncreaseContrast)
        {
            var background = Shape(DrawOpKind.Fill, rect, radius, cornerStyle, Look.Background.MultiplyAlpha(opacity));
            Append(in background);
            return;
        }

        var field = Shape(DrawOpKind.MeshGradient, rect, radius, cornerStyle, Color.White.WithAlpha(opacity));
        field.Mesh = mesh;
        field.Time = time;
        Append(in field);
    }
}
