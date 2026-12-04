namespace Glasswork.Backend;

internal static class LogToolbar
{
    private const float FitTolerance = 0.5f;

    public static float FieldWidth(float width, float chipsWidth, float minimumField) =>
        width - chipsWidth >= minimumField ? width - chipsWidth : width;

    public static bool Fits(float lineEnd, float chipWidth, float gap, float width) =>
        lineEnd + gap + chipWidth <= width + FitTolerance;
}
