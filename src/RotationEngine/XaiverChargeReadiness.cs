namespace PromeRotation.Rebuilt.Engine;

/// <summary>A legal remaining charge may be usable while another charge is on cooldown.</summary>
public static class XaiverChargeReadiness
{
    public static bool Allows(bool nativeReady, bool isCharged, int charges, bool nativeReadyExceptRecast) =>
        nativeReady || isCharged && charges > 0 && nativeReadyExceptRecast;
}
