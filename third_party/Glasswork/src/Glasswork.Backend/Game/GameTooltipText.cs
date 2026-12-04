namespace Glasswork.Backend;

/// <summary>
/// The few words a game tooltip adds around the sheets' own text, in the game client's four languages, indexed the way
/// Dalamud numbers <c>ClientLanguage</c>: Japanese 0, English 1, German 2, French 3; any other index reads English. The
/// level prefixes, the German and French words for instant, cast, recast and MP cost, the German range and the Japanese
/// MP cost are the strings the game's Addon sheet holds (read 2026-10-24); the rest are plain translations. Units stay
/// "s" for seconds and "y" for yalms in every language.
/// </summary>
internal static class GameTooltipText
{
    /// <summary>Japanese, the client's first language.</summary>
    public const int Japanese = 0;

    /// <summary>English.</summary>
    public const int English = 1;

    /// <summary>German.</summary>
    public const int German = 2;

    /// <summary>French.</summary>
    public const int French = 3;

    private static readonly string[] LevelPrefixes = ["Lv", "Lv.", "St.", "Nv"];
    private static readonly string[] Instants = ["即時", "Instant", "Sofort", "Instantané"];
    private static readonly string[] Casts = ["詠唱時間", "Cast", "Aktivieren", "Lancement"];
    private static readonly string[] Recasts = ["リキャスト時間", "Recast", "Reaktivieren", "Recharge"];
    private static readonly string[] Ranges = ["射程", "Range", "Reichweite", "Portée"];
    private static readonly string[] Radii = ["範囲", "Radius", "Radius", "Rayon"];
    private static readonly string[] ManaCosts = ["消費MP", "MP Cost", "MP-Kosten", "Coût en PM"];

    /// <summary>The prefix of a level: "Lv." in English.</summary>
    public static string LevelPrefix(int language) => Pick(LevelPrefixes, language);

    /// <summary>A cast that takes no time: "Instant" in English.</summary>
    public static string Instant(int language) => Pick(Instants, language);

    /// <summary>The cast time's label: "Cast" in English.</summary>
    public static string Cast(int language) => Pick(Casts, language);

    /// <summary>The recast time's label: "Recast" in English.</summary>
    public static string Recast(int language) => Pick(Recasts, language);

    /// <summary>The range's label: "Range" in English.</summary>
    public static string Range(int language) => Pick(Ranges, language);

    /// <summary>The area's radius label: "Radius" in English.</summary>
    public static string Radius(int language) => Pick(Radii, language);

    /// <summary>The MP cost's label: "MP Cost" in English.</summary>
    public static string ManaCost(int language) => Pick(ManaCosts, language);

    private static string Pick(string[] words, int language) => (uint)language < (uint)words.Length ? words[language] : words[English];
}
