namespace PromeRotation.Rebuilt.Engine;

public enum XaiverHealerIntent
{
    None, SingleDamage, AreaDamage, SingleHealingSpell, PartyHealingSpell,
    AfflatusSolace, AfflatusRapture, AfflatusMisery, Tetragrammaton, Assize, PresenceOfMind,
    Lustrate, Indomitability, Aetherflow, EnergyDrain, ChainStratagem,
    EssentialDignity, CelestialOpposition, Divination,
    Druochole, Ixochole, Rhizomata, Toxikon, Phlegma
}

public sealed record XaiverHealerState(
    string Job, IReadOnlyList<double> PartyHealth, double HealingThreshold, int Resource,
    int Mp, int MpReserve, bool InCombat, bool HasEnemy, bool AreaDamageMode,
    bool GcdReady, bool CanWeave, bool BurstWindow, int Addersting = 0);

public sealed record XaiverHealerPlan(XaiverHealerIntent Gcd, XaiverHealerIntent OffGcd);

/// <summary>Uses range-appropriate party health and observed action readiness to suggest one healing or damage decision.</summary>
public static class XaiverHealerRotation
{
    public static XaiverHealerPlan Evaluate(XaiverHealerState state, IReadOnlySet<XaiverHealerIntent> ready)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(ready);
        var party = XaiverHealerDiagnostics.Inspect(state.Job, state.PartyHealth, state.HealingThreshold,
            state.Resource, 3, state.Mp, state.MpReserve);
        ArgumentOutOfRangeException.ThrowIfNegative(state.Addersting);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(state.Addersting, 3);
        if (!state.InCombat || party.LivingMembers == 0)
            return new(XaiverHealerIntent.None, XaiverHealerIntent.None);

        if (party.MembersBelowThreshold > 0)
        {
            var partyHeal = party.MembersBelowThreshold > 1;
            var offGcdHeal = (state.Job, partyHeal) switch
            {
                ("WHM", false) => XaiverHealerIntent.Tetragrammaton,
                ("WHM", true) => XaiverHealerIntent.Assize,
                ("SCH", false) when state.Resource > 0 => XaiverHealerIntent.Lustrate,
                ("SCH", true) when state.Resource > 0 => XaiverHealerIntent.Indomitability,
                ("AST", false) => XaiverHealerIntent.EssentialDignity,
                ("AST", true) => XaiverHealerIntent.CelestialOpposition,
                ("SGE", false) when state.Resource > 0 => XaiverHealerIntent.Druochole,
                ("SGE", true) when state.Resource > 0 => XaiverHealerIntent.Ixochole,
                _ => XaiverHealerIntent.None
            };
            if (state.CanWeave && offGcdHeal != XaiverHealerIntent.None && ready.Contains(offGcdHeal))
                return new(XaiverHealerIntent.None, offGcdHeal);
            if (!state.GcdReady)
                return new(XaiverHealerIntent.None, XaiverHealerIntent.None);

            var lily = partyHeal ? XaiverHealerIntent.AfflatusRapture : XaiverHealerIntent.AfflatusSolace;
            if (state.Job == "WHM" && state.Resource > 0 && ready.Contains(lily))
                return new(lily, XaiverHealerIntent.None);
            var spell = partyHeal ? XaiverHealerIntent.PartyHealingSpell : XaiverHealerIntent.SingleHealingSpell;
            return new(ready.Contains(spell) ? spell : XaiverHealerIntent.None, XaiverHealerIntent.None);
        }

        var offGcd = XaiverHealerIntent.None;
        if (state.CanWeave)
        {
            offGcd = state.Job switch
            {
                "SCH" when state.Resource == 0 && ready.Contains(XaiverHealerIntent.Aetherflow) => XaiverHealerIntent.Aetherflow,
                "SGE" when state.Resource == 0 && ready.Contains(XaiverHealerIntent.Rhizomata) => XaiverHealerIntent.Rhizomata,
                "WHM" when state.HasEnemy && state.BurstWindow && ready.Contains(XaiverHealerIntent.PresenceOfMind) => XaiverHealerIntent.PresenceOfMind,
                "AST" when state.HasEnemy && state.BurstWindow && ready.Contains(XaiverHealerIntent.Divination) => XaiverHealerIntent.Divination,
                "SCH" when state.HasEnemy && state.BurstWindow && ready.Contains(XaiverHealerIntent.ChainStratagem) => XaiverHealerIntent.ChainStratagem,
                "SCH" when state.HasEnemy && party.ResourceCapped && ready.Contains(XaiverHealerIntent.EnergyDrain) => XaiverHealerIntent.EnergyDrain,
                _ => XaiverHealerIntent.None
            };
        }

        var gcd = XaiverHealerIntent.None;
        if (state.GcdReady && state.HasEnemy)
        {
            if (state.Job == "WHM" && ready.Contains(XaiverHealerIntent.AfflatusMisery))
                gcd = XaiverHealerIntent.AfflatusMisery;
            else if (state.Job == "SGE" && state.BurstWindow && !party.MpBelowReserve && ready.Contains(XaiverHealerIntent.Phlegma))
                gcd = XaiverHealerIntent.Phlegma;
            else if (state.Job == "SGE" && state.Addersting > 0 && (state.AreaDamageMode || party.MpBelowReserve) &&
                     ready.Contains(XaiverHealerIntent.Toxikon))
                gcd = XaiverHealerIntent.Toxikon;
            else if (!party.MpBelowReserve)
            {
                if (state.AreaDamageMode && ready.Contains(XaiverHealerIntent.AreaDamage))
                    gcd = XaiverHealerIntent.AreaDamage;
                else if (ready.Contains(XaiverHealerIntent.SingleDamage))
                    gcd = XaiverHealerIntent.SingleDamage;
            }
        }
        return new(gcd, offGcd);
    }
}
