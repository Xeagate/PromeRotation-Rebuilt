using System;
using System.Collections.Generic;
using Dalamud.Game;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using PromeRotation.Rebuilt.Engine;
using GameAction = Lumina.Excel.Sheets.Action;

namespace Xaiver.Dalamud;

internal sealed class RangedLivePreview
{
    private const uint Bard = 23;
    private const uint Archer = 5;
    private const uint Dancer = 38;
    private const ulong NoExplicitTarget = 0xE000_0000;

    private readonly Dictionary<uint, Dictionary<string, uint>> catalogs = new();
    private long refreshAt;

    public string Gauge { get; private set; } = "";
    public string Gcd { get; private set; } = "—";
    public string OffGcd { get; private set; } = "—";
    private (uint Job, ulong Target, bool Area) identity;

    public unsafe void Refresh(bool area)
    {
        if (!Plugin.ClientState.IsLoggedIn || Plugin.ClientState.IsPvP ||
            Plugin.ObjectTable.LocalPlayer is not { CurrentHp: > 0 } player ||
            player.ClassJob.RowId is not (Bard or Dancer))
        {
            Clear("");
            return;
        }

        if (!Plugin.Condition[ConditionFlag.InCombat] ||
            Plugin.TargetManager.Target is not IBattleNpc { IsTargetable: true, CurrentHp: > 0 } enemy)
        {
            Clear("Select a living battle target while in PvE combat.");
            return;
        }

        var job = player.ClassJob.RowId;
        var key = (job, enemy.GameObjectId, area);
        var now = Environment.TickCount64;
        if (key == identity && now < refreshAt)
            return;
        identity = key;
        refreshAt = now + 150;

        var manager = ActionManager.Instance();
        if (manager == null)
        {
            Clear("Action readiness is unavailable.");
            return;
        }

        if (!catalogs.TryGetValue(job, out var catalog))
        {
            catalog = LoadCatalog(job);
            catalogs.Add(job, catalog);
        }

        if (job == Bard)
            ReadBard(manager, catalog, enemy.GameObjectId, area, player.Level);
        else
            ReadDancer(manager, catalog, enemy.GameObjectId, area);
    }

    private unsafe void ReadBard(ActionManager* manager, Dictionary<string, uint> actions, ulong target, bool area, uint level)
    {
        var gauge = Plugin.JobGauges.Get<BRDGauge>();
        var seconds = gauge.SongTimer / 1000d;
        if (gauge.SoulVoice > 100 || gauge.Repertoire > 4 || seconds is < 0 or > 45)
        {
            Clear("Bard gauge is outside the supported range.");
            return;
        }
        Gauge = $"Soul Voice {gauge.SoulVoice}/100 · Repertoire {gauge.Repertoire} · {gauge.Song} {seconds:F1}s";

        var labels = new Dictionary<XaiverBardAction, string>();
        Add(XaiverBardAction.SingleFiller, "Heavy Shot", "Burst Shot");
        Add(XaiverBardAction.AreaFiller, "Quick Nock", "Ladonsbite");
        Add(XaiverBardAction.SingleProc, "Straight Shot", "Refulgent Arrow");
        Add(XaiverBardAction.AreaProc, "Shadowbite");
        Add(XaiverBardAction.ApexArrow, "Apex Arrow");
        Add(XaiverBardAction.BlastArrow, "Blast Arrow");
        Add(XaiverBardAction.PitchPerfect, "Pitch Perfect");
        Add(XaiverBardAction.SingleCharge, "Bloodletter", "Heartbreak Shot");
        Add(XaiverBardAction.AreaCharge, "Rain of Death");

        var (gcd, weave) = GetWindow(manager, actions, "Heavy Shot", "Burst Shot");
        var chargedRow = Resolve(manager, actions, "Bloodletter", "Heartbreak Shot");
        var maxCharges = chargedRow != 0 ? ActionManager.GetMaxCharges(chargedRow, level) : 0;
        var atChargeCap = maxCharges > 0 && manager->GetCurrentCharges(chargedRow) >= maxCharges;
        // Do not guess target lifetime, song rotation, or a party burst window.
        var plan = XaiverRangedRotation.EvaluateBard(true, true, area, gcd, weave, false,
            gauge.SoulVoice, gauge.Repertoire, atChargeCap, new HashSet<XaiverBardAction>(labels.Keys),
            new XaiverBardMaintenance(SongRemainingSeconds: seconds));
        Gcd = labels.GetValueOrDefault(plan.Gcd, "—");
        OffGcd = labels.GetValueOrDefault(plan.OffGcd, "—");

        void Add(XaiverBardAction kind, params string[] names)
        {
            var charged = kind is XaiverBardAction.SingleCharge or XaiverBardAction.AreaCharge;
            if (TryReady(manager, actions, target, charged, names) is { } label)
                labels[kind] = label;
        }
    }

    private unsafe void ReadDancer(ActionManager* manager, Dictionary<string, uint> actions, ulong target, bool area)
    {
        var gauge = Plugin.JobGauges.Get<DNCGauge>();
        if (gauge.Esprit > 100 || gauge.Feathers > 4)
        {
            Clear("Dancer gauge is outside the supported range.");
            return;
        }
        Gauge = $"Esprit {gauge.Esprit}/100 · Feathers {gauge.Feathers}/4";
        if (gauge.IsDancing)
        {
            Gcd = "Dance in progress; follow the in-game step gauge.";
            OffGcd = "—";
            return;
        }

        var labels = new Dictionary<XaiverDancerAction, string>();
        var previous = manager->Combo.Timer > 0 ? manager->Combo.Action : 0;
        Add(XaiverDancerAction.SingleCombo, target,
            previous != 0 && previous == actions.GetValueOrDefault("Cascade") ? "Fountain" : "Cascade");
        Add(XaiverDancerAction.AreaCombo, NoExplicitTarget,
            previous != 0 && previous == actions.GetValueOrDefault("Windmill") ? "Bladeshower" : "Windmill");
        Add(XaiverDancerAction.SingleProc, target, "Fountainfall", "Reverse Cascade");
        Add(XaiverDancerAction.AreaProc, NoExplicitTarget, "Bloodshower", "Rising Windmill");
        Add(XaiverDancerAction.SaberDance, target, "Saber Dance", "Dance of the Dawn");
        if (labels.GetValueOrDefault(XaiverDancerAction.SaberDance) == "Dance of the Dawn")
        {
            labels.Remove(XaiverDancerAction.SaberDance);
            labels[XaiverDancerAction.DanceOfTheDawn] = "Dance of the Dawn";
        }
        Add(XaiverDancerAction.StandardStep, NoExplicitTarget, "Standard Step");
        Add(XaiverDancerAction.Tillana, NoExplicitTarget, "Tillana");
        Add(XaiverDancerAction.StarfallDance, target, "Starfall Dance");
        Add(XaiverDancerAction.LastDance, target, "Last Dance");
        Add(XaiverDancerAction.FinishingMove, NoExplicitTarget, "Finishing Move");
        Add(XaiverDancerAction.FanDance, target, "Fan Dance");
        Add(XaiverDancerAction.FanDanceII, NoExplicitTarget, "Fan Dance II");
        Add(XaiverDancerAction.FanDanceIII, target, "Fan Dance III");
        Add(XaiverDancerAction.FanDanceIV, target, "Fan Dance IV");

        var (gcd, weave) = GetWindow(manager, actions, "Cascade");
        var plan = XaiverRangedRotation.EvaluateDancer(true, true, area, gcd, weave, false,
            gauge.Esprit, gauge.Feathers, false, XaiverDancerAction.None,
            new HashSet<XaiverDancerAction>(labels.Keys));
        Gcd = labels.GetValueOrDefault(plan.Gcd, "—");
        OffGcd = labels.GetValueOrDefault(plan.OffGcd, "—");

        void Add(XaiverDancerAction kind, ulong onTarget, params string[] names)
        {
            if (TryReady(manager, actions, onTarget, false, names) is { } label)
                labels[kind] = label;
        }
    }

    private static Dictionary<string, uint> LoadCatalog(uint job)
    {
        var result = new Dictionary<string, uint>(StringComparer.Ordinal);
        var ambiguous = new HashSet<string>(StringComparer.Ordinal);
        foreach (var action in Plugin.DataManager.GetExcelSheet<GameAction>(ClientLanguage.English))
        {
            if (action.IsPvP || (action.ClassJob.RowId != job && (job != Bard || action.ClassJob.RowId != Archer)))
                continue;
            var name = action.Name.ToString();
            if (!result.TryAdd(name, action.RowId))
                ambiguous.Add(name);
        }
        foreach (var name in ambiguous)
            result.Remove(name);
        return result;
    }

    private static unsafe uint Resolve(ActionManager* manager, Dictionary<string, uint> actions, params string[] names)
    {
        foreach (var name in names)
        {
            if (!actions.TryGetValue(name, out var row))
                continue;
            var adjusted = manager->GetAdjustedActionId(row);
            foreach (var known in names)
                if (actions.TryGetValue(known, out var allowed) && adjusted == allowed)
                    return adjusted;
        }
        return 0;
    }

    private static unsafe string? TryReady(ActionManager* manager, Dictionary<string, uint> actions,
        ulong target, bool charged, params string[] names)
    {
        // Proc alternatives can map to different actions. Check each known family member.
        foreach (var name in names)
        {
            if (!actions.TryGetValue(name, out var row))
                continue;
            var adjusted = manager->GetAdjustedActionId(row);
            foreach (var known in names)
            {
                if (!actions.TryGetValue(known, out var allowed) || adjusted != allowed)
                    continue;
                if ((!charged || manager->GetCurrentCharges(adjusted) > 0) &&
                    manager->GetActionStatus(ActionType.Action, adjusted, target, !charged) == 0)
                    return known;
            }
        }
        return null;
    }

    private static unsafe (bool Gcd, bool Weave) GetWindow(
        ActionManager* manager, Dictionary<string, uint> actions, params string[] names)
    {
        if (manager->ActionQueued || !float.IsFinite(manager->AnimationLock) || manager->AnimationLock > 0)
            return (false, false);
        var reference = Resolve(manager, actions, names);
        if (reference == 0)
            return (false, false);
        if (!manager->IsRecastTimerActive(ActionType.Action, reference))
            return (true, false);
        var remaining = manager->GetRecastTime(ActionType.Action, reference) -
                        manager->GetRecastTimeElapsed(ActionType.Action, reference);
        return (false, float.IsFinite(remaining) && remaining >= XaiverMachinistLivePolicy.MinimumWeaveSeconds);
    }

    private void Clear(string status)
    {
        identity = default;
        Gauge = status;
        Gcd = "—";
        OffGcd = "—";
    }
}
