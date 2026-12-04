using System;

namespace Glasswork.Backend;

internal static class GradientShade
{
    private const int AlphaShift = 24;
    private const float ByteScale = 1f / 255f;

    public static uint Shade(Color top, Color bottom, float fraction, uint existing)
    {
        var existingAlpha = (existing >> AlphaShift) * ByteScale;
        var color = Color.Lerp(top, bottom, Math.Clamp(fraction, 0f, 1f));
        return color.MultiplyAlpha(existingAlpha).ToAbgr();
    }
}
