namespace PromeRotation.Rebuilt.Engine;

/// <summary>Known Viper PvE potency procs from the native status sheet.</summary>
public static class XaiverViperProcPolicy
{
    public static uint StarterBuff(string? adjustedAction) => adjustedAction switch
    {
        "Steel Fangs" or "Steel Maw" => 3672, // Honed Steel
        "Reaving Fangs" or "Reaving Maw" => 3772, // Honed Reavers
        _ => 0,
    };

    public static uint FinisherBuff(string? adjustedAction) => adjustedAction switch
    {
        "Flanksting Strike" => 3645,
        "Flanksbane Fang" => 3646,
        "Hindsting Strike" => 3647,
        "Hindsbane Fang" => 3648,
        "Jagged Maw" => 3649,
        "Bloodied Maw" => 3650,
        _ => 0,
    };

    public static uint TwinBuff(string? adjustedAction) => adjustedAction switch
    {
        "Twinfang Bite" => 3657, // Hunter's Venom
        "Twinblood Bite" => 3658, // Swiftskin's Venom
        "Twinfang Thresh" => 3659, // Fellhunter's Venom
        "Twinblood Thresh" => 3660, // Fellskin's Venom
        "Uncoiled Twinfang" => 3665,
        "Uncoiled Twinblood" => 3666,
        _ => 0,
    };

    public static bool IsTwinProcConfirmed(string? adjustedAction, uint observedStatus) =>
        observedStatus != 0 && TwinBuff(adjustedAction) == observedStatus;
}
