namespace XaiverRotation.Engine;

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
public static partial class XaiverHealerRotation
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
            var offGcdHeal = state.Job switch
            {
                "WHM" => HealWHM(state, partyHeal),
                "SCH" => HealSCH(state, partyHeal),
                "AST" => HealAST(state, partyHeal),
                "SGE" => HealSGE(state, partyHeal),
                _ => XaiverHealerIntent.None
            };
            if (state.CanWeave && offGcdHeal != XaiverHealerIntent.None && ready.Contains(offGcdHeal))
                return new(XaiverHealerIntent.None, offGcdHeal);
            if (!state.GcdReady)
                return new(XaiverHealerIntent.None, XaiverHealerIntent.None);

            var lily = state.Job == "WHM" ? LilyWHM(state, ready, partyHeal) : XaiverHealerIntent.None;
            if (lily != XaiverHealerIntent.None)
                return new(lily, XaiverHealerIntent.None);
            var spell = partyHeal ? XaiverHealerIntent.PartyHealingSpell : XaiverHealerIntent.SingleHealingSpell;
            return new(ready.Contains(spell) ? spell : XaiverHealerIntent.None, XaiverHealerIntent.None);
        }

        var offGcd = XaiverHealerIntent.None;
        if (state.CanWeave)
        {
            offGcd = state.Job switch
            {
                "SCH" => WeaveSCH(state, ready, party.ResourceCapped),
                "SGE" => WeaveSGE(state, ready, party.ResourceCapped),
                "WHM" => WeaveWHM(state, ready, party.ResourceCapped),
                "AST" => WeaveAST(state, ready, party.ResourceCapped),
                _ => XaiverHealerIntent.None
            };
        }

        var gcd = XaiverHealerIntent.None;
        if (state.GcdReady && state.HasEnemy)
        {
            gcd = state.Job switch
            {
                "WHM" => DamageWHM(ready),
                "SGE" => DamageSGE(state, ready, party.MpBelowReserve),
                _ => XaiverHealerIntent.None
            };
            if (gcd == XaiverHealerIntent.None && !party.MpBelowReserve)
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
