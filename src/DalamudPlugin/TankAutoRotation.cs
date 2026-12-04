using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Enums;
using FFXIVClientStructs.FFXIV.Client.Game;
using PromeRotation.Rebuilt.Engine;
using GameAction = Lumina.Excel.Sheets.Action;

namespace Xaiver.Dalamud;

internal sealed class TankAutoRotation
{
    private const ulong Self = 0xE000_0000;
    private const uint FightOrFlightStatus = 76;
    private const uint GoringBladeReadyStatus = 3847;
    private const uint SurgingTempestStatus = 2677;
    private const uint BloodfestStatus = 5051;
    private const int DefensiveMpReserve = 3000;
    private const uint ScornStatus = 3837;
    private const uint BladeOfHonorReadyStatus = 3831;
    private const uint ReadyToReignStatus = 3840;
    private const uint ReadyToBreakStatus = 3886;
    private static readonly string[] Swords =
        ["Fast Blade","Riot Blade","Rage of Halone","Royal Authority","Total Eclipse","Prominence",
         "Holy Spirit","Holy Circle","Confiteor","Blade of Faith","Blade of Truth","Blade of Valor",
         "Atonement","Supplication","Sepulchre","Goring Blade","Fight or Flight","Requiescat","Imperator","Blade of Honor",
         "Circle of Scorn","Spirits Within","Expiacion"];
    private static readonly string[] Axes =
        ["Heavy Swing","Maim","Storm's Path","Storm's Eye","Overpower","Mythril Tempest","Inner Beast","Fell Cleave",
         "Steel Cyclone","Decimate","Inner Chaos","Chaotic Cyclone","Berserk","Inner Release","Infuriate","Upheaval","Orogeny",
         "Primal Rend","Primal Ruination","Primal Wrath"];
    private static readonly string[] Greatswords =
        ["Hard Slash","Syphon Strike","Souleater","Unleash","Stalwart Soul","Bloodspiller","Quietus","Scarlet Delirium",
         "Comeuppance","Torcleaver","Impalement","Flood of Darkness","Flood of Shadow","Edge of Darkness","Edge of Shadow",
         "Blood Weapon","Delirium","Carve and Spit","Abyssal Drain","Living Shadow","Disesteem","Shadowbringer"];
    private static readonly string[] Gunblades =
        ["Keen Edge","Brutal Shell","Solid Barrel","Demon Slice","Demon Slaughter","Burst Strike","Fated Circle",
         "Gnashing Fang","Savage Claw","Wicked Talon","Double Down","Continuation","Jugular Rip","Abdomen Tear",
         "Eye Gouge","Hypervelocity","Fated Brand","No Mercy","Danger Zone","Blasting Zone","Bow Shock","Sonic Break","Bloodfest","Reign of Beasts","Noble Blood","Lion Heart"];

    private readonly Dictionary<string, uint> rows = new(StringComparer.Ordinal);
    private XaiverTankJob job;
    private bool area;
    private long nextAttempt;
    private int weavesUsed;
    private float lastRemaining;
    public string Status { get; private set; } = "關閉";

    public bool Start(uint jobRow, bool areaMode)
    {
        string[] names;
        uint baseJob;
        (job, names, baseJob) = jobRow switch
        {
            19 => (XaiverTankJob.Paladin, Swords, 1u),
            21 => (XaiverTankJob.Warrior, Axes, 3u),
            32 => (XaiverTankJob.DarkKnight, Greatswords, 32u),
            37 => (XaiverTankJob.Gunbreaker, Gunblades, 37u),
            _ => (default, [], 0u)
        };
        if (names.Length == 0)
            return false;
        rows.Clear();
        var expected = names.ToHashSet(StringComparer.Ordinal);
        var ambiguous = new HashSet<string>(StringComparer.Ordinal);
        foreach (var a in Plugin.DataManager.GetExcelSheet<GameAction>(ClientLanguage.English))
        {
            if (a.IsPvP || (a.ClassJob.RowId != jobRow && a.ClassJob.RowId != baseJob))
                continue;
            var name = a.Name.ToString();
            if (expected.Contains(name) && !rows.TryAdd(name, a.RowId))
                ambiguous.Add(name);
        }
        foreach (var name in ambiguous)
            rows.Remove(name);
        if (!rows.ContainsKey(names[0]))
        {
            Status = "無法驗證該職業的起手技能，未啟動。";
            return false;
        }
        area = areaMode;
        nextAttempt = 0;
        weavesUsed = 0;
        lastRemaining = 0;
        Status = area ? "已啟動坦克群怪模式（預覽）。" : "已啟動坦克單體模式（預覽）。";
        return true;
    }

    public void Stop(string reason) => Status = reason;

    public unsafe void Update(IPlayerCharacter actor, IBattleNpc target)
    {
        var now = Environment.TickCount64;
        if (now < nextAttempt)
            return;
        nextAttempt = now + 100;
        var m = ActionManager.Instance();
        if (m == null || m->ActionQueued || !float.IsFinite(m->AnimationLock) || m->AnimationLock > 0)
            return;
        var first = job switch
        {
            XaiverTankJob.Paladin => "Fast Blade", XaiverTankJob.Warrior => "Heavy Swing",
            XaiverTankJob.DarkKnight => "Hard Slash", _ => "Keen Edge"
        };
        // This row reads the GCD clock only; skill switches still gate all outgoing actions.
        if (!rows.TryGetValue(first, out var gcdReference) || gcdReference == 0)
        {
            Status = "無法讀取坦克的公共冷卻。";
            return;
        }
        // A manually selected anchor must be close for self-centred attacks.
        var separation = Vector2.Distance(new(actor.Position.X, actor.Position.Z), new(target.Position.X, target.Position.Z));
        var near = float.IsFinite(separation) && separation <= 5 + Math.Max(0, target.HitboxRadius);
        if (!near)
        {
            Status = "目標不在近戰範圍，請靠近後再試。";
            return;
        }
        bool gcd = !m->IsRecastTimerActive(ActionType.Action, gcdReference);
        var cycle = gcd ? 0 : m->GetRecastTime(ActionType.Action, gcdReference);
        var elapsed = gcd ? 0 : m->GetRecastTimeElapsed(ActionType.Action, gcdReference);
        var remaining = cycle - elapsed;
        if (!float.IsFinite(remaining))
            return;
        if (gcd || (elapsed <= 0.25f && remaining > lastRemaining + 0.5f))
            weavesUsed = 0;
        lastRemaining = remaining;
        var weave = !gcd && XaiverWeaveBudget.CanWeave(weavesUsed, remaining, shortGcd: XaiverWeaveBudget.IsShortCycle(cycle), animationLock: m->AnimationLock);
        if (!gcd && !weave)
            return;

        var singleTarget = target.GameObjectId;
        var source = actor.EntityId;
        var mp = (int)actor.CurrentMp;
        if (mp is < 0 or > 10000)
            return;
        var previous = m->Combo.Timer > 0 ? m->Combo.Action : 0;
        var single = default(ResolvedAction);
        var group = default(ResolvedAction);
        var choices = new Dictionary<XaiverTankIntent, ResolvedAction>();
        int gauge = 0, capacity = 100;
        bool free = false, darkArts = false, burst = false;
        bool Known(string name) => rows.ContainsKey(name);
        float Remaining(uint id) => actor.StatusList.Where(s => s.SourceId == source && s.StatusId == id &&
            float.IsFinite(s.RemainingTime) && s.RemainingTime > 0).Select(s => s.RemainingTime).DefaultIfEmpty(0).Max();
        bool Own(uint id) => Remaining(id) > 0;
        bool Prior(string name) => rows.GetValueOrDefault(name) is uint row && row != 0 && previous == row;
        ResolvedAction Ready(string name, ulong on, params string[] upgrades) =>
            GetReady(m, on, name, false, upgrades);
        float EnabledCooldown(string name)
        {
            var action = Resolve(m, name, []);
            if (!action.IsValid) return float.PositiveInfinity;
            if (!m->IsRecastTimerActive(ActionType.Action, action.Id)) return 0;
            return m->GetRecastTime(ActionType.Action, action.Id) -
                   m->GetRecastTimeElapsed(ActionType.Action, action.Id);
        }
        void Add(XaiverTankIntent intent, string name, ulong on, params string[] upgrades)
        {
            if (Ready(name, on, upgrades) is { IsValid: true } a)
                choices[intent] = a;
        }

        switch (job)
        {
            case XaiverTankJob.Paladin:
                gauge = Plugin.JobGauges.Get<PLDGauge>().OathGauge;
                single = Prior("Riot Blade") ? Ready("Rage of Halone", singleTarget, "Royal Authority") :
                    Prior("Fast Blade") && Known("Riot Blade") ? Ready("Riot Blade", singleTarget) : Ready(first, singleTarget);
                group = Prior("Total Eclipse") && Known("Prominence") ? Ready("Prominence", Self) : Ready("Total Eclipse", Self);
                if (gcd)
                {
                    var spell = Ready("Confiteor", singleTarget, "Blade of Faith", "Blade of Truth", "Blade of Valor");
                    if (spell.IsValid && Submit(m, spell)) return;
                    var recast = ActionManager.GetAdjustedRecastTime(ActionType.Action, gcdReference) / 1000f;
                    if (XaiverTankBurstPreparation.MayUseGoringBlade(area, Remaining(GoringBladeReadyStatus),
                        Own(FightOrFlightStatus), recast) && Submit(m, Ready("Goring Blade", singleTarget))) return;
                    var follow = Ready("Atonement", singleTarget, "Supplication", "Sepulchre");
                    if (follow.IsValid && Submit(m, follow)) return;
                }
                if (Own(2673) || Own(1368))
                {
                    Add(XaiverTankIntent.HolySpirit, "Holy Spirit", singleTarget);
                    Add(XaiverTankIntent.HolyCircle, "Holy Circle", Self);
                }
                var fightOrFlight = rows.GetValueOrDefault("Fight or Flight");
                var alignMagicBurst = fightOrFlight != 0 && Plugin.AllowsSkill(fightOrFlight);
                var honor = default(ResolvedAction);
                if (weave && Own(BladeOfHonorReadyStatus) &&
                    Plugin.AllowsSkill(rows.GetValueOrDefault("Requiescat"), rows.GetValueOrDefault("Imperator")))
                {
                    honor = Ready("Requiescat", singleTarget, "Blade of Honor");
                    if (!honor.IsValid) honor = Ready("Imperator", singleTarget, "Blade of Honor");
                }
                if (weave && TryOffGcd(m, honor.Name == "Blade of Honor" ? honor : default,
                    Ready("Fight or Flight", Self),
                    !alignMagicBurst || Own(FightOrFlightStatus) ? Ready("Requiescat", singleTarget, "Imperator") : default,
                    Ready("Circle of Scorn", Self),
                    Ready("Spirits Within", singleTarget, "Expiacion"))) return;
                break;

            case XaiverTankJob.Warrior:
                gauge = Plugin.JobGauges.Get<WARGauge>().BeastGauge;
                free = Own(1177);
                var tempest = Remaining(SurgingTempestStatus);
                var canEstablishTempest =
                    (actor.Level >= 50 && Resolve(m, "Storm's Eye", []).IsValid &&
                        Resolve(m, "Maim", []).IsValid && Resolve(m, first, []).IsValid) ||
                    (area && actor.Level >= 40 && Resolve(m, "Mythril Tempest", []).IsValid &&
                        Resolve(m, "Overpower", []).IsValid);
                var canBeginWarriorBurst = XaiverTankBurstPreparation.MayStartWarriorBurst(canEstablishTempest, tempest > 0);
                burst = !free && canBeginWarriorBurst;
                single = Prior("Maim") ? Ready(tempest <= 12 && Resolve(m, "Storm's Eye", []).IsValid && actor.Level >= 50
                        ? "Storm's Eye" : "Storm's Path", singleTarget) :
                    Prior("Heavy Swing") && Known("Maim") ? Ready("Maim", singleTarget) : Ready(first, singleTarget);
                group = Prior("Overpower") && Known("Mythril Tempest") ? Ready("Mythril Tempest", Self) : Ready("Overpower", Self);
                if (canBeginWarriorBurst || gauge >= 90)
                {
                    Add(XaiverTankIntent.BeastSingleSpender, "Inner Beast", singleTarget, "Fell Cleave", "Inner Chaos");
                    Add(XaiverTankIntent.BeastAreaSpender, "Steel Cyclone", Self, "Decimate", "Chaotic Cyclone");
                }
                if (canBeginWarriorBurst)
                    Add(XaiverTankIntent.InnerRelease, "Berserk", Self, "Inner Release");
                if (weave && canBeginWarriorBurst && GetReady(m, Self, "Infuriate", true, []) is { IsValid: true } infuriate)
                {
                    var max = ActionManager.GetMaxCharges(infuriate.Id, actor.Level);
                    var charges = m->GetCurrentCharges(infuriate.Id);
                    if (XaiverTankBurstPreparation.MaySpendInfuriate(gauge, (int)charges, max,
                        Own(1897), free, Own(86), tempest > 0) && TryOffGcd(m, infuriate)) return;
                }
                // Primal Rend is a movement action and remains manual. Only accept its verified non-movement follow-up.
                if (gcd && Ready("Primal Rend", singleTarget, "Primal Ruination") is { Name: "Primal Ruination" } ruination &&
                    Submit(m, ruination)) return;
                if (weave && canBeginWarriorBurst &&
                    TryOffGcd(m, Ready("Berserk", Self, "Inner Release", "Primal Wrath"),
                        Ready("Inner Release", Self, "Primal Wrath"),
                        area ? Ready("Orogeny", Self) : default, Ready("Upheaval", singleTarget))) return;
                break;

            case XaiverTankJob.DarkKnight:
                var dark = Plugin.JobGauges.Get<DRKGauge>();
                gauge = dark.Blood;
                darkArts = dark.HasDarkArts;
                free = Own(1972) || dark.DeliriumComboStep > 0;
                single = Prior("Syphon Strike") ? Ready("Souleater", singleTarget) :
                    Prior("Hard Slash") && Known("Syphon Strike") ? Ready("Syphon Strike", singleTarget) : Ready(first, singleTarget);
                group = Prior("Unleash") && Known("Stalwart Soul") ? Ready("Stalwart Soul", Self) : Ready("Unleash", Self);
                if (gcd && Own(ScornStatus) && Submit(m, Ready("Disesteem", singleTarget))) return;
                Add(XaiverTankIntent.Bloodspiller, "Bloodspiller", singleTarget, "Scarlet Delirium", "Comeuppance", "Torcleaver");
                Add(XaiverTankIntent.Quietus, "Quietus", Self, "Impalement");
                Add(XaiverTankIntent.Edge, "Edge of Darkness", singleTarget, "Edge of Shadow");
                Add(XaiverTankIntent.Flood, "Flood of Darkness", singleTarget, "Flood of Shadow");
                var darkside = dark.DarksideTimeRemaining > 0;
                if (!choices.ContainsKey(XaiverTankIntent.Edge) && choices.TryGetValue(XaiverTankIntent.Flood, out var syncedFlood))
                    choices[XaiverTankIntent.Edge] = syncedFlood;
                if (weave && XaiverTankBurstPreparation.ShouldApplyDarkside(darkside, mp, darkArts, DefensiveMpReserve) &&
                    TryOffGcd(m, choices.GetValueOrDefault(area ? XaiverTankIntent.Flood : XaiverTankIntent.Edge),
                        choices.GetValueOrDefault(XaiverTankIntent.Edge))) return;
                if (weave && TryOffGcd(m, Ready("Living Shadow", Self),
                    Ready("Blood Weapon", Self, "Delirium"),
                    darkside ? GetReady(m, singleTarget, "Shadowbringer", true, []) : default,
                    area ? Ready("Abyssal Drain", singleTarget) : default, Ready("Carve and Spit", singleTarget))) return;
                break;

            case XaiverTankJob.Gunbreaker:
                var gun = Plugin.JobGauges.Get<GNBGauge>();
                gauge = gun.Ammo;
                var bloodfest = Own(BloodfestStatus);
                capacity = XaiverTankBurstPreparation.LiveCartridgeCapacity(actor.Level, gauge, bloodfest);
                burst = Own(1831);
                single = Prior("Brutal Shell") ? Ready("Solid Barrel", singleTarget) :
                    Prior("Keen Edge") && Known("Brutal Shell") ? Ready("Brutal Shell", singleTarget) : Ready(first, singleTarget);
                group = Prior("Demon Slice") && Known("Demon Slaughter") ? Ready("Demon Slaughter", Self) : Ready("Demon Slice", Self);
                if (gcd && gun.AmmoComboStep != 0)
                {
                    var chain = Ready("Gnashing Fang", singleTarget, "Savage Claw", "Wicked Talon");
                    if ((chain.Name is "Savage Claw" or "Wicked Talon") && Submit(m, chain)) return;
                }
                if (gcd)
                {
                    // The public gauge documents AmmoComboStep only for Gnashing Fang.
                    // The exact native transformation is sufficient evidence for the Reign follow-up.
                    var reignChain = Ready("Reign of Beasts", singleTarget, "Noble Blood", "Lion Heart");
                    if ((reignChain.Name is "Noble Blood" or "Lion Heart") && Submit(m, reignChain)) return;
                }
                Add(XaiverTankIntent.BurstStrike, "Burst Strike", singleTarget);
                Add(XaiverTankIntent.FatedCircle, "Fated Circle", Self);
                Add(XaiverTankIntent.DoubleDown, "Double Down", Self);
                var fang = GetReady(m, singleTarget, "Gnashing Fang", true, []);
                if (fang.IsValid) choices[XaiverTankIntent.GnashingFang] = fang;
                if (gcd && gun.AmmoComboStep == 0 && burst && gauge >= 2 &&
                    Submit(m, choices.GetValueOrDefault(XaiverTankIntent.DoubleDown))) return;
                if (gcd && !area && gun.AmmoComboStep == 0 && gauge >= 1 && fang.IsValid &&
                    ActionManager.GetMaxCharges(fang.Id, actor.Level) >= 2 && m->GetCurrentCharges(fang.Id) >= 2 &&
                    Submit(m, fang)) return;
                var reignSeconds = Remaining(ReadyToReignStatus);
                if (gcd && gun.AmmoComboStep == 0 && reignSeconds > 0 && (burst || reignSeconds <= 8 ||
                    !Resolve(m, "No Mercy", []).IsValid || EnabledCooldown("No Mercy") >= reignSeconds) &&
                    Submit(m, Ready("Reign of Beasts", singleTarget))) return;
                var sonicSeconds = Remaining(ReadyToBreakStatus);
                if (gcd && gun.AmmoComboStep == 0 && sonicSeconds > 0 &&
                    (burst || sonicSeconds <= 3) && Submit(m, Ready("Sonic Break", singleTarget))) return;
                if (gcd && actor.Level >= (area ? 96 : 86) && !bloodfest &&
                    XaiverTankBurstPreparation.ShouldCreateCartridgeSpace(
                        gauge, capacity, burst, EnabledCooldown("No Mercy"), EnabledCooldown("Bloodfest")))
                {
                    var spender = area ? choices.GetValueOrDefault(XaiverTankIntent.FatedCircle) : default;
                    if (!spender.IsValid) spender = choices.GetValueOrDefault(XaiverTankIntent.BurstStrike);
                    if (Submit(m, spender)) return;
                }
                // Bloodfest draws from the current hostile target and produces additional temporary cartridges.
                var refill = XaiverTankBurstPreparation.MayUseBloodfest(actor.Level, gauge, bloodfest)
                    ? Ready("Bloodfest", singleTarget) : default;
                if (weave && TryOffGcd(m, Ready("Continuation", singleTarget, "Jugular Rip", "Abdomen Tear",
                    "Eye Gouge", "Hypervelocity", "Fated Brand"), refill,
                    burst ? default : Ready("No Mercy", Self),
                    Ready("Danger Zone", singleTarget, "Blasting Zone"),
                    Ready("Bow Shock", Self))) return;
                break;
        }

        if (gauge < 0 || gauge > capacity)
            return;
        // A disabled, rejected or level-synced follow-up must not leave a whole mode idle.
        if (!single.IsValid) single = Ready(first, singleTarget);
        if (!group.IsValid)
        {
            var groupStarter = job switch
            {
                XaiverTankJob.Paladin => "Total Eclipse", XaiverTankJob.Warrior => "Overpower",
                XaiverTankJob.DarkKnight => "Unleash", _ => "Demon Slice",
            };
            group = Ready(groupStarter, Self);
        }
        if (single.IsValid) choices[XaiverTankIntent.SingleCombo] = single;
        if (group.IsValid) choices[XaiverTankIntent.AreaCombo] = group;
        var state = new XaiverTankCombatState(job, true, true, area, gcd, weave, burst, gauge, capacity,
            mp, DefensiveMpReserve, free, darkArts, false, false);
        var plan = XaiverTankRotation.Evaluate(state, choices.Keys.ToHashSet());
        if (gcd)
        {
            if (!choices.TryGetValue(plan.Gcd, out var action))
                Status = "公共冷卻已就緒，但沒有可用的坦克技能。請檢查距離、等級同步和技能開關。";
            else if (!Submit(m, action))
                Status = "遊戲未接受技能，請檢查目標距離與目前狀態。";
        }
        if (weave && choices.TryGetValue(plan.OffGcd, out var off) && Submit(m, off, weave: true)) weavesUsed++;
    }

    private unsafe bool TryOffGcd(ActionManager* manager, params ResolvedAction[] actions)
    {
        foreach (var action in actions)
            if (action.IsValid && Submit(manager, action, weave: true))
            {
                weavesUsed++;
                return true;
            }
        return false;
    }

    private unsafe ResolvedAction Resolve(ActionManager* manager, string name, string[] upgrades)
    {
        // Resolve only known English data rows. Never pass an unexpected adjusted action to the client.
        if (!rows.TryGetValue(name, out var baseId))
            return default;
        var adjusted = manager->GetAdjustedActionId(baseId);
        if (!Plugin.AllowsSkill(baseId, adjusted)) return default;
        if (adjusted == baseId)
            return new(adjusted, 0, name);
        foreach (var upgrade in upgrades)
            if (rows.TryGetValue(upgrade, out var id) && adjusted == id)
                return new(adjusted, 0, upgrade);
        return default;
    }

    private unsafe ResolvedAction GetReady(ActionManager* manager, ulong target, string name, bool charged, string[] upgrades)
    {
        var action = Resolve(manager, name, upgrades);
        if (!action.IsValid ||
            (charged ? manager->GetCurrentCharges(action.Id) == 0 : manager->IsRecastTimerActive(ActionType.Action, action.Id)) ||
            manager->GetActionStatus(ActionType.Action, action.Id, target, !charged) != 0)
            return default;
        return action with { Target = target };
    }

    private unsafe bool Submit(ActionManager* manager, ResolvedAction action, bool weave = false)
    {
        if (!action.IsValid || !Plugin.AllowsSkill(action.Id) || !manager->UseAction(ActionType.Action, action.Id, action.Target))
            return false;
        nextAttempt = Environment.TickCount64 + (weave ? XaiverWeaveBudget.RetryMilliseconds : 600);
        if (!weave) weavesUsed = 0;
        Plugin.Trace.Accepted(action.Id, action.Name, Environment.TickCount64);
        Status = $"已送出：{UiZhTw.Label(action.Name)}";
        return true;
    }

    private readonly record struct ResolvedAction(uint Id, ulong Target, string Name)
    {
        public bool IsValid => Id != 0;
    }
}
