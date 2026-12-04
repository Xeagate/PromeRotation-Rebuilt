using System.Globalization;

namespace PromeRotation.Rebuilt.Engine;

public static class XaiverStatusDuration
{
    /// <summary>
    /// Permanent or company auras can expose a short actor-status refresh interval, not their
    /// actual expiration. Do not present lane/slot timers or invent an expiry for these effects.
    /// </summary>
    public static string Format(float rawSeconds, bool companyAction, bool permanent)
    {
        if (companyAction) return "部隊效果生效";
        if (permanent) return "持續生效";
        if (!float.IsFinite(rawSeconds) || rawSeconds <= 0 || rawSeconds > int.MaxValue / 2)
            return "—";
        if (rawSeconds < .05f) return "<0.1 秒";
        if (rawSeconds < 60)
            return rawSeconds.ToString("F1", CultureInfo.InvariantCulture) + " 秒";

        var seconds = (int)Math.Ceiling(rawSeconds);
        var minutes = seconds / 60;
        var hours = minutes / 60;
        return hours > 0
            ? $"{hours} 小時 {minutes % 60:00} 分"
            : $"{minutes} 分 {seconds % 60:00} 秒";
    }
}
