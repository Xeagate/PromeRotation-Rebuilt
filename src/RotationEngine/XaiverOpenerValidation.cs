namespace XaiverRotation.Engine;

public enum XaiverOpenerIssue
{
    None,
    UnknownSkill,
    PvpSkill,
    WrongJob,
    WrongKind,
    GroundTarget,
    WrongTarget,
    UnknownItem,
    NotBurstMedicine,
    SkillDisabled,
    ItemMissing,
}

public readonly record struct XaiverOpenerActionFacts(
    bool Exists, bool PvP, bool MatchesJob, uint Category, bool Ground, bool CanSelf, bool CanHostile);

/// <summary>Shared structural checks. Cooldown, charges, range and transient transforms
/// are evaluated by the live executor at the moment of submission, never guessed here.</summary>
public static class XaiverOpenerValidation
{
    public static XaiverOpenerIssue CheckAction(XaiverOpenerAction action, XaiverOpenerActionFacts facts)
    {
        if (!facts.Exists) return XaiverOpenerIssue.UnknownSkill;
        if (facts.PvP) return XaiverOpenerIssue.PvpSkill;
        if (!facts.MatchesJob) return XaiverOpenerIssue.WrongJob;
        if (facts.Ground) return XaiverOpenerIssue.GroundTarget;
        var kindMatches = action.Kind switch
        {
            XaiverOpenerActionKind.Gcd => facts.Category is 2 or 3,
            XaiverOpenerActionKind.Ability => facts.Category == 4,
            _ => false
        };
        if (!kindMatches) return XaiverOpenerIssue.WrongKind;
        if (action.Self ? !facts.CanSelf : !facts.CanHostile) return XaiverOpenerIssue.WrongTarget;
        return XaiverOpenerIssue.None;
    }

    public static XaiverOpenerIssue CheckItem(bool exists, bool isBurstMedicine)
        => !exists ? XaiverOpenerIssue.UnknownItem : !isBurstMedicine
            ? XaiverOpenerIssue.NotBurstMedicine : XaiverOpenerIssue.None;

    public static bool BlocksArming(XaiverOpenerIssue issue)
        => issue is not (XaiverOpenerIssue.None or XaiverOpenerIssue.SkillDisabled or XaiverOpenerIssue.ItemMissing);
}
