namespace PromeRotation.Rebuilt.Engine;

public sealed record CombatSnapshot(
    DateTimeOffset CapturedAt,
    string Job,
    bool InCombat,
    double GlobalCooldownRemainingSeconds,
    IReadOnlyDictionary<uint, ActionSnapshot> Actions,
    IReadOnlySet<uint> PlayerStatuses,
    IReadOnlySet<uint> TargetStatuses,
    double? PlayerHpPercent = null,
    double? TargetHpPercent = null,
    double? TargetDistance = null,
    IReadOnlyDictionary<string, double>? Resources = null,
    IReadOnlyDictionary<string, double>? Gauge = null);

public sealed record ActionSnapshot(
    uint ActionId,
    bool IsUnlocked,
    bool IsUsable,
    double CooldownRemainingSeconds,
    int Charges,
    int MaximumCharges,
    bool IsGlobalCooldown);

public sealed record RotationContext(
    CombatSnapshot Snapshot,
    IReadOnlyDictionary<string, bool> Toggles);

public sealed record RotationDecision(
    uint ActionId,
    string Resolver,
    string Reason,
    DecisionKind Kind = DecisionKind.UseAction);

public enum DecisionKind { UseAction, Wait, NoAction }
