namespace XaiverRotation.Engine;

/// <summary>Independent mode routing for offline decision previews. Never authorizes action submission.</summary>
public enum XaiverDecisionMode { None, Pve, Pvp }

public readonly record struct XaiverDecisionContext(bool LoggedIn, bool IsPvp, uint Job, uint Territory);

public static class XaiverDecisionRouting
{
    public static XaiverDecisionMode Resolve(XaiverDecisionContext context)
    {
        if (!context.LoggedIn || context.Job == 0 || context.Territory == 0)
            return XaiverDecisionMode.None;
        if (context.IsPvp)
            return XaiverPvpCatalog.Find(context.Job) is null
                ? XaiverDecisionMode.None : XaiverDecisionMode.Pvp;
        return XaiverDecisionMode.Pve;
    }
}

/// <summary>Separate synthetic PvP practice session; never shares PvE execution state.</summary>
public sealed class XaiverPvpDecisionSession
{
    private XaiverDecisionContext? context;
    public XaiverPvpPractice? Practice { get; private set; }

    public void Observe(XaiverDecisionContext next)
    {
        if (context != next || XaiverDecisionRouting.Resolve(next) != XaiverDecisionMode.Pvp)
            Practice = null;
        context = next;
    }

    public bool StartSynthetic(XaiverPvpExercise exercise)
    {
        if (context is not { } current || XaiverDecisionRouting.Resolve(current) != XaiverDecisionMode.Pvp)
            return false;
        Practice = new XaiverPvpPractice(current.Job, exercise);
        return true;
    }

    public void Reset()
    {
        Practice = null;
        context = null;
    }
}
