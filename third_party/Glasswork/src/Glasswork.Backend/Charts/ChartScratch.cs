using System;
using System.Numerics;

namespace Glasswork.Backend.Charts;

internal static class ChartScratch
{
    private const int InitialLength = 64;

    private static Vector2[] points = new Vector2[InitialLength];
    private static Color[] colors = new Color[InitialLength];
    private static float[] first = new float[InitialLength];
    private static float[] second = new float[InitialLength];
    private static float[] third = new float[InitialLength];

    public static Span<Vector2> Points(int length) => Take(ref points, length);

    public static Span<Color> Colors(int length) => Take(ref colors, length);

    public static Span<float> First(int length) => Take(ref first, length);

    public static Span<float> Second(int length) => Take(ref second, length);

    public static Span<float> Third(int length) => Take(ref third, length);

    private static Span<T> Take<T>(ref T[] buffer, int length)
    {
        length = Math.Max(length, 0);
        if (buffer.Length < length)
        {
            buffer = new T[ArrayShelf<T>.SizeFor(length)];
        }

        return buffer.AsSpan(0, length);
    }
}
