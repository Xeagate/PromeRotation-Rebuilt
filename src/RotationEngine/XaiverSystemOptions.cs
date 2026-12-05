namespace XaiverRotation.Engine;

public enum XaiverSystemStop { None, Transition, Cutscene, DutyCompleted, Death }

public static class XaiverSystemOptions
{
    public const int DefaultTargetRefresh = 350;
    public const int MinTargetRefresh = 100;
    public const int MaxTargetRefresh = 1000;
    public const int MinBarHeight = 8;
    public const int MaxBarHeight = 32;

    public static int TargetRefresh(int milliseconds) =>
        Math.Clamp(milliseconds, MinTargetRefresh, MaxTargetRefresh);

    // Zero keeps the client's natural height for existing settings.
    public static int GcdBarHeight(int pixels) =>
        pixels == 0 ? 0 : Math.Clamp(pixels, MinBarHeight, MaxBarHeight);

    public static XaiverSystemStop StopReason(bool transition, bool cutscene, bool dutyCompleted,
        bool dead, bool stopOnDutyCompleted, bool stopOnDeath) =>
        transition ? XaiverSystemStop.Transition :
        cutscene ? XaiverSystemStop.Cutscene :
        dutyCompleted && stopOnDutyCompleted ? XaiverSystemStop.DutyCompleted :
        dead && stopOnDeath ? XaiverSystemStop.Death : XaiverSystemStop.None;

    public static bool Matches(string query, string title, string keywords) =>
        query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .All(term => title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                         keywords.Contains(term, StringComparison.OrdinalIgnoreCase));
}
