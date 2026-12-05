using System.Globalization;
using System.Text.Json;

namespace PromeRotation.Rebuilt.Engine;

public readonly record struct XaiverTimelineJobNode(string Type, uint Job, string Label, string Description);

/// <summary>Local provider descriptors and typed validation for vetted job nodes, without discovering or executing external code.</summary>
public static class XaiverTimelineJobNodes
{
    private const string BardType = "bardsongduration";
    public static IReadOnlyList<XaiverTimelineJobNode> Supported { get; } = Array.AsReadOnly(new[]
    {
        new XaiverTimelineJobNode(BardType, 23, "詩人歌長", "每首 3–45 秒；須明確允許，僅對本場戰鬥有效。")
    });

    internal static bool TryRead(string? type, JsonElement parameters, out XaiverBardSongDurations songs)
    {
        songs = default;
        if (type != BardType) return false;
        songs = new(Seconds("wanderer"), Seconds("mage"), Seconds("army"));
        return true;

        int Seconds(string name)
        {
            if (parameters.ValueKind == JsonValueKind.Object && parameters.TryGetProperty(name, out var value))
            {
                double v = double.NaN;
                if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var n)) v = n;
                if (value.ValueKind == JsonValueKind.String &&
                    double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var s)) v = s;
                if (double.IsFinite(v) && v is >= 3 and <= 45)
                    return (int)Math.Round(v, MidpointRounding.AwayFromZero);
            }
            throw new FormatException("詩人歌長節點必須為每首 3–45 秒。");
        }
    }
}
