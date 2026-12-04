using System;
using System.Numerics;

namespace Glasswork.Effects;

internal static class MeshGradientPaths
{
    public const float OrbitRadius = 0.3f;
    public const float DriftX = 0.14f;
    public const float DriftY = 0.12f;
    private const float FullTurn = MathF.PI * 2f;
    private const float AngleJitter = 0.35f;
    private const float NearestOrbit = 0.75f;
    private const float FarthestOrbit = 1.1f;
    private const double SecondsPerMinute = 60.0;
    private const float UnitScale = 1f / 16777216f;
    private const int RotationSalt = 1;
    private const int AngleSalt = 2;
    private const int OrbitSalt = 3;
    private const int FrequencySalt = 4;
    private const int PhaseXSalt = 5;
    private const int PhaseYSalt = 6;
    private const int HorizontalFrequencies = 2;
    private const int VerticalFrequencies = 3;

    public static MeshGradientPlacement Place(in MeshGradientSpec spec, double time)
    {
        var count = Math.Clamp(spec.Colors.Length, 1, MeshGradientSpec.MaxColors);
        var speed = float.IsFinite(spec.Speed) ? spec.Speed : 0f;
        var cycles = double.IsFinite(time) ? time * speed / SecondsPerMinute : 0.0;
        var turn = (float)((cycles - Math.Floor(cycles)) * FullTurn);
        var rotation = Unit(spec.Seed, 0, RotationSalt) * FullTurn;
        return new MeshGradientPlacement(count, turn, rotation);
    }

    public static Vector2 Point(in MeshGradientSpec spec, in MeshGradientPlacement placement, int index)
    {
        var seed = spec.Seed;
        var sector = FullTurn / placement.Count;
        var angle = placement.Rotation + sector * index + (Unit(seed, index, AngleSalt) - 0.5f) * AngleJitter * sector;
        var orbit = OrbitRadius * (NearestOrbit + (FarthestOrbit - NearestOrbit) * Unit(seed, index, OrbitSalt));
        var frequencies = Hash(seed, index, FrequencySalt);
        var horizontal = 1 + (int)(frequencies % HorizontalFrequencies);
        var vertical = 1 + (int)(frequencies / HorizontalFrequencies % VerticalFrequencies);
        var phaseX = Unit(seed, index, PhaseXSalt) * FullTurn;
        var phaseY = Unit(seed, index, PhaseYSalt) * FullTurn;
        var x = 0.5f + orbit * MathF.Cos(angle) + DriftX * MathF.Sin(horizontal * placement.Turn + phaseX);
        var y = 0.5f + orbit * MathF.Sin(angle) + DriftY * MathF.Sin(vertical * placement.Turn + phaseY);
        return new Vector2(Clamp01(x), Clamp01(y));
    }

    public static float Clamp01(float value) => float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 0f;

    private static float Unit(int seed, int index, int salt) => (Hash(seed, index, salt) >> 8) * UnitScale;

    // The constants are MurmurHash3's: the golden-ratio mix of the inputs and the fmix32 finaliser (public domain).
    private static uint Hash(int seed, int index, int salt)
    {
        var value = unchecked((uint)seed * 0x9E3779B1u ^ (uint)(index + 1) * 0x85EBCA6Bu ^ (uint)salt * 0xC2B2AE35u);
        value ^= value >> 16;
        value = unchecked(value * 0x85EBCA6Bu);
        value ^= value >> 13;
        value = unchecked(value * 0xC2B2AE35u);
        value ^= value >> 16;
        return value;
    }
}
