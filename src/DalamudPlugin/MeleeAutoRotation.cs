using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game;
using Dalamud.Game.ClientState.JobGauge.Enums;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using PromeRotation.Rebuilt.Engine;
using GameAction = Lumina.Excel.Sheets.Action;

namespace Xaiver.Dalamud;

internal sealed class MeleeAutoRotation
{
    private const ulong Self = 0xE000_0000;
    private static readonly IReadOnlyDictionary<uint, string[]> Allowed = new Dictionary<uint, string[]>
    {
        [20] = ["Bootshine","Leaping Opo","Dragon Kick","True Strike","Rising Raptor","Twin Snakes","Snap Punch","Pouncing Coeurl","Demolish",
            "Arm of the Destroyer","Shadow of the Destroyer","Four-point Fury","Rockbreaker","Perfect Balance","Masterful Blitz","Elixir Field","Elixir Burst",
            "Flint Strike","Rising Phoenix","Celestial Revolution","Tornado Kick","Phantom Rush","Steel Peak","The Forbidden Chakra",
            "Howling Fist","Enlightenment","Brotherhood","Riddle of Fire","Riddle of Wind","Wind's Reply","Fire's Reply"],
        [22] = ["True Thrust","Raiden Thrust","Vorpal Thrust","Lance Barrage","Full Thrust","Heavens' Thrust","Disembowel","Spiral Blow",
            "Chaos Thrust","Chaotic Spring","Fang and Claw","Wheeling Thrust","Drakesbane",
            "Doom Spike","Draconian Fury","Sonic Thrust","Coerthan Torment","Lance Charge","Battle Litany","Geirskogul","Nastrond",
            "Mirage Dive","Wyrmwind Thrust","Jump","High Jump","Rise of the Dragon","Starcross","Life Surge"],
        [30] = ["Spinning Edge","Gust Slash","Aeolian Edge","Armor Crush","Death Blossom","Hakke Mujinsatsu","Ten","Chi","Jin","Kassatsu","Ninjutsu",
            "Fuma Shuriken","Raiton","Katon","Hyosho Ranryu","Goka Mekkyaku","Suiton","Trick Attack","Kunai's Bane","Rabbit Medium","Bhavacakra","Zesho Meppo","Hellfrog Medium","Deathfrog Medium","Bunshin","Mug","Dokumori","Dream Within a Dream","Assassinate","Phantom Kamaitachi","Fleeting Raiju","Tenri Jindo"],
        [34] = ["Hakaze","Gyofu","Jinpu","Shifu","Gekko","Kasha","Yukikaze","Fuga","Fuko","Mangetsu","Oka",
            "Iaijutsu","Higanbana","Tenka Goken","Midare Setsugekka","Tendo Goken","Tendo Setsugekka",
            "Tsubame-gaeshi","Kaeshi: Goken","Kaeshi: Setsugekka","Tendo Kaeshi Goken","Tendo Kaeshi Setsugekka",
            "Hissatsu: Shinten","Hissatsu: Kyuten","Hissatsu: Senei","Hissatsu: Guren","Meikyo Shisui","Ikishoten","Shoha","Ogi Namikiri","Kaeshi: Namikiri","Zanshin"],
        [39] = ["Slice","Waxing Slice","Infernal Slice","Spinning Scythe","Nightmare Scythe","Shadow of Death","Whorl of Death",
            "Soul Slice","Soul Scythe","Gibbet","Gallows","Guillotine","Executioner's Gibbet","Executioner's Gallows","Executioner's Guillotine","Blood Stalk","Unveiled Gibbet","Unveiled Gallows","Grim Swathe","Gluttony",
            "Enshroud","Void Reaping","Cross Reaping","Grim Reaping","Communio","Arcane Circle","Lemure's Slice","Lemure's Scythe","Plentiful Harvest","Sacrificium","Perfectio"],
        [41] = ["Steel Fangs","Reaving Fangs","Hunter's Sting","Swiftskin's Sting","Flanksting Strike","Flanksbane Fang","Hindsting Strike","Hindsbane Fang",
            "Steel Maw","Reaving Maw","Hunter's Bite","Swiftskin's Bite","Jagged Maw","Bloodied Maw",
            "Vicewinder","Vicepit","Hunter's Coil","Swiftskin's Coil","Hunter's Den","Swiftskin's Den","Uncoiled Fury",
            "Twinfang","Twinblood","Twinfang Bite","Twinblood Bite","Twinfang Thresh","Twinblood Thresh","Uncoiled Twinfang","Uncoiled Twinblood",
            "Reawaken","First Generation","Second Generation","Third Generation","Fourth Generation","Ouroboros","Serpent's Ire",
            "Death Rattle","Last Lash","First Legacy","Second Legacy","Third Legacy","Fourth Legacy","Serpent's Tail"],
    };
    private readonly Dictionary<string, uint> rows = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> unlockLevels = new(StringComparer.Ordinal);
    private uint job;
    private bool area;
    private long nextAttempt;
    private int weavesUsed;
    private float lastRemaining;
    private string? lastWeaponskill;
    private uint lastWeaponskillId;
    private long lastWeaponskillAt;
    private XaiverMudraProgress mudra;
    private XaiverMudraRoute mudraRoute;
    private long mudraStart;
    private ulong mudraTarget;
    private ulong suitonBurstTarget;
    private long suitonBurstUntil;
    private bool awaitingSuitonStatus;
    internal bool KeepTargetForMudra => mudra != XaiverMudraProgress.Inactive;
    internal bool IsHalted { get; private set; }
    public string Status { get; private set; } = "關閉";

    public bool Start(uint selectedJob, bool areaMode)
    {
        if (!Allowed.TryGetValue(selectedJob, out var list))
            return false;
        rows.Clear();
        unlockLevels.Clear();
        var required = list.ToHashSet(StringComparer.Ordinal);
        var baseJob = selectedJob switch { 20 => 2u, 22 => 4u, 30 => 29u, _ => selectedJob };
        var ambiguous = new HashSet<string>(StringComparer.Ordinal);
        foreach (var a in Plugin.DataManager.GetExcelSheet<GameAction>(ClientLanguage.English))
        {
            if (a.IsPvP) continue;
            var nativeName = a.Name.ToString();
            var verified = XaiverMeleeActionRows.NativeException(selectedJob, a.RowId, a.ClassJobCategory.RowId,
                nativeName, a.IsPvP);
            if (verified is null && a.ClassJob.RowId != selectedJob && a.ClassJob.RowId != baseJob) continue;
            var name = verified ?? nativeName;
            if (!required.Contains(name)) continue;
            // The same English name also exists on the adjusted PvE mudra rows.
            if (selectedJob == 30 && name is ("Ten" or "Chi" or "Jin") &&
                a.RowId is not (2259 or 2261 or 2263)) continue;
            // Avoid same-name Ten Chi Jin variants; this state machine doesn't own TCJ.
            if (selectedJob == 30 && name == "Fuma Shuriken" && a.RowId != 2265) continue;
            if (selectedJob == 30 && name == "Katon" && a.RowId != 2266) continue;
            if (selectedJob == 30 && name == "Raiton" && a.RowId != 2267) continue;
            if (selectedJob == 30 && name == "Suiton" && a.RowId != 2271) continue;
            if (selectedJob == 30 && name == "Trick Attack" && a.RowId != 2258) continue;
            if (selectedJob == 30 && name == "Kunai's Bane" && a.RowId != 36958) continue;
            if (rows.TryAdd(name, a.RowId)) unlockLevels[name] = a.ClassJobLevel;
            else ambiguous.Add(name);
        }
        foreach (var name in ambiguous)
            rows.Remove(name);
        if (!rows.ContainsKey(list[0]))
        {
            Status = "無法驗證該近戰職業的起手技能，未啟動。";
            return false;
        }
        job = selectedJob;
        area = areaMode;
        nextAttempt = 0;
        weavesUsed = 0;
        lastRemaining = 0;
        lastWeaponskill = null;
        lastWeaponskillId = 0;
        lastWeaponskillAt = 0;
        mudra = XaiverMudraProgress.Inactive;
        mudraTarget = 0;
        ClearSuitonBurst();
        IsHalted = false;
        Status = "已啟動近戰自動循環（預覽）。";
        return true;
    }

    public void Stop(string reason)
    {
        Status = reason;
        mudra = XaiverMudraProgress.Inactive;
        mudraTarget = 0;
        ClearSuitonBurst();
        IsHalted = false;
    }

    private void ClearSuitonBurst()
    {
        suitonBurstTarget = 0;
        suitonBurstUntil = 0;
        awaitingSuitonStatus = false;
    }

    public unsafe void Update(IPlayerCharacter actor, IBattleNpc target)
    {
        var now = Environment.TickCount64;
        if (now < nextAttempt)
            return;
        nextAttempt = now + 100;
        var m = ActionManager.Instance();
        if (m == null || m->ActionQueued || !float.IsFinite(m->AnimationLock) || m->AnimationLock > 0 ||
            (actor.StatusFlags & StatusFlags.IsCasting) != 0)
            return;
        var distance = Vector2.Distance(new(actor.Position.X, actor.Position.Z), new(target.Position.X, target.Position.Z)) -
                       Math.Max(0, target.HitboxRadius);
        if (!float.IsFinite(distance) || distance > (area ? 5 : 3.5f)) return;
        var enemy = target.GameObjectId;
        var source = actor.EntityId;
        float Remaining(uint id, bool onTarget = false)
        {
            var statuses = onTarget ? target.StatusList : actor.StatusList;
            foreach (var s in statuses)
                if (s.StatusId == id && s.SourceId == source && float.IsFinite(s.RemainingTime) && s.RemainingTime > 0)
                    return s.RemainingTime;
            return 0;
        }
        bool Known(string name) => rows.ContainsKey(name) &&
            (!unlockLevels.TryGetValue(name, out var unlock) || unlock <= actor.Level);
        bool Enabled(string name) => Known(name) && rows.TryGetValue(name, out var enabledId) &&
            Plugin.AllowsSkill(enabledId);
        float? CooldownLeft(string name)
        {
            if (!Enabled(name) || !rows.TryGetValue(name, out var id) || !m->IsRecastTimerActive(ActionType.Action, id))
                return null;
            var left = m->GetRecastTime(ActionType.Action, id) - m->GetRecastTimeElapsed(ActionType.Action, id);
            return float.IsFinite(left) && left > 0 ? left : null;
        }
        bool Prev(params string[] names) => m->Combo.Timer > 0 &&
            names.Any(n => rows.TryGetValue(n, out var id) && id == m->Combo.Action);
        ActionChoice Target(string action, params string[] upgrades) => Ready(m, enemy, action, upgrades);
        ActionChoice Around(string action, params string[] upgrades) => Ready(m, Self, action, upgrades);
        ActionChoice Area(string action, params string[] upgrades) => area ? Around(action, upgrades) : default;
        ActionChoice First(params ActionChoice[] actions) => actions.FirstOrDefault(a => a.IsValid);

        ActionChoice MudraInput(string name)
        {
            if (!Enabled(name) || !rows.TryGetValue(name, out var root)) return default;
            var adjusted = m->GetAdjustedActionId(root);
            return XaiverMeleeLivePolicy.IsVerifiedMudraId(name, adjusted) && Plugin.AllowsSkill(root, adjusted)
                ? new(adjusted, Self, name) : default;
        }

        if (job == 30 && mudra != XaiverMudraProgress.Inactive)
        {
            if (mudraTarget != enemy)
            {
                Status = "結印期間目標已變更，循環已停止。";
                IsHalted = true;
                return;
            }
            if (now - mudraStart > 4500)
            {
                Status = "未確認結印狀態，循環已停止。";
                IsHalted = true;
                return;
            }
            if (!Enabled("Ninjutsu") || !Enabled(XaiverMeleeLivePolicy.MudraResult(mudraRoute)) ||
                (mudraRoute == XaiverMudraRoute.Suiton && !Resolve(m, "Trick Attack", ["Kunai's Bane"]).IsValid))
            {
                Status = "結印所需技能已停用，循環已停止。";
                IsHalted = true;
                return;
            }
            // Observe interim forms without submitting them, even when the player has disabled
            // those damage spells (for example Raiton while building Suiton).
            var jutsuRoot = rows["Ninjutsu"];
            var jutsuId = m->GetAdjustedActionId(jutsuRoot);
            var jutsuName = new[] { "Ninjutsu","Fuma Shuriken","Raiton","Katon","Hyosho Ranryu","Goka Mekkyaku","Suiton","Rabbit Medium" }
                .FirstOrDefault(name => rows.TryGetValue(name, out var id) && id == jutsuId);
            if (jutsuName is null) return;
            var step = XaiverMeleeLivePolicy.NextMudra(mudra, mudraRoute, jutsuName);
            if (step == XaiverMudraDecision.Reject)
            {
                Status = "結印狀態與預期不符，循環已停止。";
                IsHalted = true;
            }
            else if (step is XaiverMudraDecision.EnterTen or XaiverMudraDecision.EnterChi or XaiverMudraDecision.EnterJin)
            {
                var input = MudraInput(step == XaiverMudraDecision.EnterTen ? "Ten" :
                    step == XaiverMudraDecision.EnterChi ? "Chi" : "Jin");
                if (input.IsValid && m->GetActionStatus(ActionType.Action, input.Id, Self, false) == 0 &&
                    Submit(m, input with { Target = Self }, 480))
                    mudra = mudra == XaiverMudraProgress.AwaitingSecond
                        ? XaiverMudraProgress.AwaitingThird : XaiverMudraProgress.AwaitingSecond;
            }
            else if (step == XaiverMudraDecision.Cast && Plugin.AllowsSkill(jutsuRoot, jutsuId) &&
                     m->GetActionStatus(ActionType.Action, jutsuId, enemy) == 0 &&
                     Submit(m, new(jutsuId, enemy, jutsuName), 650))
            {
                if (mudraRoute == XaiverMudraRoute.Suiton)
                {
                    suitonBurstTarget = enemy;
                    suitonBurstUntil = now + 3500;
                    awaitingSuitonStatus = true;
                }
                mudra = XaiverMudraProgress.Inactive;
                mudraTarget = 0;
            }
            return;
        }

        var firstName = Allowed[job][0];
        var referenceId = rows[firstName];
        bool gcd = !m->IsRecastTimerActive(ActionType.Action, referenceId);
        var remaining = gcd ? 0 : m->GetRecastTime(ActionType.Action, referenceId) - m->GetRecastTimeElapsed(ActionType.Action, referenceId);
        if (!float.IsFinite(remaining)) return;
        if (lastWeaponskillId != 0 && now - lastWeaponskillAt <= 4000 &&
            XaiverMeleeLivePolicy.HasMeleeSpecialRecast(job, lastWeaponskill) &&
            m->IsRecastTimerActive(ActionType.Action, lastWeaponskillId))
        {
            var time = m->GetRecastTime(ActionType.Action, lastWeaponskillId);
            var extra = time - m->GetRecastTimeElapsed(ActionType.Action, lastWeaponskillId);
            if (float.IsFinite(time) && float.IsFinite(extra) && time is > 0 and <= 4 && extra > 0)
            {
                // Preserve both native gates. In particular a ready base combo row
                // isn't a free weaponskill during a special Reaping/Generation recast.
                gcd = false;
                remaining = Math.Max(remaining, extra);
            }
        }
        if (gcd || remaining > lastRemaining + 0.15f) weavesUsed = 0;
        lastRemaining = remaining;
        // These transformation GCDs can run shorter than the ordinary melee clock.
        bool shortGcd = job == 39 && Plugin.JobGauges.Get<RPRGauge>().EnshroudedTimeRemaining > 0 ||
            job == 41 && Plugin.JobGauges.Get<VPRGauge>().AnguineTribute > 0;
        bool weave = !gcd && XaiverWeaveBudget.CanWeave(weavesUsed, remaining, shortGcd, m->AnimationLock);
        if (!gcd && !weave) return;

        ActionChoice action = default;
        switch (job)
        {
            case 20: // Monk: observed forms and selective resource/burst actions.
                var monk = Plugin.JobGauges.Get<MNKGauge>();
                bool perfectBalance = Remaining(110) > 0;
                ActionChoice Opo() => First(Area("Arm of the Destroyer","Shadow of the Destroyer"),
                    monk.OpoOpoFury == 0 && Known("Dragon Kick") ? Target("Dragon Kick") : default,
                    Target(firstName,"Leaping Opo"));
                ActionChoice Raptor() => First(Area("Four-point Fury"),
                    monk.RaptorFury == 0 && Known("Twin Snakes") ? Target("Twin Snakes") : default,
                    Target("True Strike","Rising Raptor"));
                ActionChoice Coeurl() => First(Area("Rockbreaker"),
                    monk.CoeurlFury == 0 && Known("Demolish") ? Target("Demolish") : default,
                    Target("Snap Punch","Pouncing Coeurl"));
                if (gcd)
                {
                    action = First(Target("Masterful Blitz","Celestial Revolution","Tornado Kick","Phantom Rush"),
                        Around("Masterful Blitz","Elixir Field","Elixir Burst","Flint Strike","Rising Phoenix"));
                    if (!action.IsValid && perfectBalance && Known("Masterful Blitz"))
                    {
                        bool HasBeast(BeastChakra kind) =>
                            monk.BeastChakra1 == kind || monk.BeastChakra2 == kind || monk.BeastChakra3 == kind;
                        if (monk.Nadi.HasFlag(Nadi.Lunar) && !monk.Nadi.HasFlag(Nadi.Solar))
                            action = First(!HasBeast(BeastChakra.OpoOpo) ? Opo() : default,
                                !HasBeast(BeastChakra.Raptor) ? Raptor() : default,
                                !HasBeast(BeastChakra.Coeurl) ? Coeurl() : default,
                                Opo(), Raptor(), Coeurl());
                        else action = First(Opo(), Raptor(), Coeurl());
                        if (!action.IsValid) return;
                    }
                    if (!action.IsValid)
                        action = First(Target("Fire's Reply"), Target("Wind's Reply"),
                            Remaining(2513) > 0 ? Opo() :
                            Remaining(109) > 0 ? Coeurl() : Remaining(108) > 0 ? Raptor() : Opo());
                }
                else
                {
                    bool afterOpo = lastWeaponskill is "Bootshine" or "Leaping Opo" or "Dragon Kick" or
                        "Arm of the Destroyer" or "Shadow of the Destroyer";
                    var balance = afterOpo && !perfectBalance && Enabled("Masterful Blitz") &&
                        monk.BeastChakra1 == BeastChakra.None ? Around("Perfect Balance") : default;
                    bool prepareBalance = CooldownLeft("Riddle of Fire") is > 0 and <= 6f;
                    var riddle = Around("Riddle of Fire");
                    var brotherhood = Around("Brotherhood");
                    var alignBuffs = riddle.IsValid && brotherhood.IsValid && weavesUsed == 0 &&
                        !shortGcd && XaiverWeaveBudget.CanFitTwo(remaining);
                    var chakraSpend = monk.Chakra >= 5 ? First(area ? Target("Howling Fist","Enlightenment") : default,
                        Target("Steel Peak","The Forbidden Chakra")) : default;
                    var chakraAtRisk = XaiverMeleeLivePolicy.ShouldPrioritizeMonkChakra(monk.Chakra, Remaining(1182));
                    action = First(chakraAtRisk ? chakraSpend : default,
                        prepareBalance ? balance : default, alignBuffs ? brotherhood : default,
                        riddle, brotherhood, balance, Around("Riddle of Wind"), chakraSpend);
                }
                break;

            case 22: // Dragoon: Power Surge route, positional combo branches and melee-safe weaves.
                var dragoon = Plugin.JobGauges.Get<DRGGauge>();
                if (gcd)
                {
                    if (area)
                        action = First(Prev("Sonic Thrust") ? Target("Coerthan Torment") : default,
                            Prev("Doom Spike","Draconian Fury") ? Target("Sonic Thrust") : default,
                            Target("Doom Spike","Draconian Fury"));
                    if (!action.IsValid)
                    {
                        action = First(Prev("Fang and Claw","Wheeling Thrust") ? Target("Drakesbane") : default,
                            Prev("Full Thrust","Heavens' Thrust") ? Target("Fang and Claw") : default,
                            Prev("Chaos Thrust","Chaotic Spring") ? Target("Wheeling Thrust") : default,
                            Prev("Disembowel","Spiral Blow") ? Target("Chaos Thrust","Chaotic Spring") : default,
                            Prev("Vorpal Thrust","Lance Barrage") ? Target("Full Thrust","Heavens' Thrust") : default,
                            Prev("True Thrust","Raiden Thrust") && Remaining(2720) <= 12 ? Target("Disembowel","Spiral Blow") : default,
                            Prev("True Thrust","Raiden Thrust") ? Target("Vorpal Thrust","Lance Barrage") : default,
                            Target(firstName,"Raiden Thrust"));
                    }
                }
                else
                {
                    bool finisherNext = area && Known("Doom Spike")
                        ? Prev("Sonic Thrust") && Enabled("Coerthan Torment")
                        : Prev("Vorpal Thrust","Lance Barrage") && Enabled("Full Thrust") ||
                          Prev("Fang and Claw","Wheeling Thrust") && Enabled("Drakesbane");
                    bool powerSurgeNext = Remaining(2720) <= 0 &&
                        (area && Known("Doom Spike")
                            ? Prev("Doom Spike","Draconian Fury") && Enabled("Sonic Thrust")
                            : Prev("True Thrust","Raiden Thrust") && Enabled("Disembowel"));
                    action = First(!powerSurgeNext && XaiverMeleeLivePolicy.CanUseDragoonLanceCharge(CooldownLeft("Battle Litany"))
                            ? Around("Lance Charge") : default,
                        !powerSurgeNext ? Around("Battle Litany") : default, finisherNext ? Around("Life Surge") : default,
                        !powerSurgeNext ? First(Remaining(3844) > 0 ? Target("Nastrond") : default,
                            Target("Geirskogul","Nastrond")) : default,
                        dragoon.FirstmindsFocusCount >= 2 ? Target("Wyrmwind Thrust") : default,
                        Target("Mirage Dive"), Target("Starcross"), Target("Rise of the Dragon"), Target("Jump","High Jump"));
                }
                break;

            case 30: // Ninja: never guess a mudra or take over a manually started one.
                var ninja = Plugin.JobGauges.Get<NINGauge>();
                if (Remaining(496) > 0 || Remaining(1186) > 0) return;
                var kassatsuRoute = area ? XaiverMudraRoute.Goka : XaiverMudraRoute.Hyosho;
                bool CanBeginRoute(XaiverMudraRoute route)
                {
                    var second = XaiverMeleeLivePolicy.MudraSecond(route);
                    var third = XaiverMeleeLivePolicy.MudraThird(route);
                    return Enabled("Ninjutsu") && Enabled(XaiverMeleeLivePolicy.MudraStarter(route)) &&
                        (second is null || Enabled(second)) &&
                        (third is null || Enabled(third)) &&
                        Enabled(XaiverMeleeLivePolicy.MudraResult(route));
                }
                bool kassatsuActive = Remaining(497) > 0;
                bool kassatsuRouteEnabled = CanBeginRoute(kassatsuRoute);
                var shadowWalker = Remaining(3848);
                if (suitonBurstTarget != 0)
                {
                    if (enemy != suitonBurstTarget || now >= suitonBurstUntil)
                        ClearSuitonBurst();
                    else if (awaitingSuitonStatus && shadowWalker > 0)
                    {
                        suitonBurstUntil = now + (long)(shadowWalker * 1000);
                        awaitingSuitonStatus = false;
                    }
                    else if (!awaitingSuitonStatus && shadowWalker <= 0)
                        ClearSuitonBurst();
                }
                var trick = Resolve(m, "Trick Attack", ["Kunai's Bane"]);
                bool trickRecastActive = trick.IsValid && m->IsRecastTimerActive(ActionType.Action, trick.Id);
                float? trickLeft = trickRecastActive
                    ? m->GetRecastTime(ActionType.Action, trick.Id) - m->GetRecastTimeElapsed(ActionType.Action, trick.Id)
                    : null;
                bool setupSuiton = suitonBurstTarget == 0 && XaiverMeleeLivePolicy.CanBeginSuiton(
                    CanBeginRoute(XaiverMudraRoute.Suiton), trick.IsValid, shadowWalker > 0, kassatsuActive,
                    trickRecastActive, trickLeft);
                if (gcd)
                {
                    action = setupSuiton || kassatsuActive && kassatsuRouteEnabled ? default :
                        First(Target("Fleeting Raiju"), Target("Phantom Kamaitachi"));
                    var route = kassatsuActive && kassatsuRouteEnabled ? kassatsuRoute :
                        setupSuiton ? XaiverMudraRoute.Suiton :
                        !Known("Chi") ? XaiverMudraRoute.Fuma : area ? XaiverMudraRoute.Katon : XaiverMudraRoute.Raiton;
                    bool powered = route is XaiverMudraRoute.Goka or XaiverMudraRoute.Hyosho;
                    var starter = XaiverMeleeLivePolicy.MudraStarter(route);
                    var input = MudraInput(starter);
                    var jutsu = Resolve(m, "Ninjutsu", []);
                    bool holdMudraForStrike = XaiverMeleeLivePolicy.HoldNinjaMudraForStrike(
                        trick.IsValid, suitonBurstTarget == enemy, shadowWalker, trickRecastActive);
                    if (!action.IsValid && !holdMudraForStrike && (!kassatsuActive || powered || actor.Level < 76) &&
                        CanBeginRoute(route) && jutsu.IsValid && input.IsValid &&
                        (powered || (rows.TryGetValue(starter, out var root) && m->GetCurrentCharges(root) != 0)) &&
                        m->GetActionStatus(ActionType.Action, input.Id, Self, false) == 0 && Submit(m, input, 480))
                    {
                        mudraRoute = route;
                        mudra = route == XaiverMudraRoute.Fuma ? XaiverMudraProgress.AwaitingSingle : XaiverMudraProgress.AwaitingFirst;
                        mudraStart = now;
                        mudraTarget = enemy;
                        return;
                    }
                    if (!action.IsValid)
                        action = area && Known("Death Blossom")
                            ? Prev("Death Blossom") && Known("Hakke Mujinsatsu") ? Around("Hakke Mujinsatsu") : Around("Death Blossom")
                            : Prev("Gust Slash") && Known("Aeolian Edge")
                                ? Target(ninja.Kazematoi == 0 && Known("Armor Crush") ? "Armor Crush" : "Aeolian Edge")
                                : Prev("Spinning Edge") && Known("Gust Slash") ? Target("Gust Slash") : Target(firstName);
                }
                else
                {
                    var ninkiSpend = ninja.Ninki >= 50 ? First(Around("Bunshin"),
                        !area ? Target("Bhavacakra","Zesho Meppo") : default,
                        Target("Hellfrog Medium","Deathfrog Medium")) : default;
                    var trickReady = XaiverMeleeLivePolicy.CanFinishSuitonBurst(trick.IsValid,
                        suitonBurstTarget == enemy, shadowWalker > 0)
                        ? Target("Trick Attack","Kunai's Bane") : default;
                    var dokumori = XaiverMeleeLivePolicy.CanGainNinkiFromMug(ninja.Ninki) ?
                        Target("Mug","Dokumori") : default;
                    bool canLead = trickReady.IsValid && dokumori.IsValid &&
                        XaiverMeleeLivePolicy.CanLeadNinjaBurstWithDokumori(ninja.Ninki, shadowWalker,
                            weavesUsed, remaining, shortGcd);
                    action = First(canLead ? dokumori : default, trickReady,
                        Remaining(3851) > 0 ? Target("Tenri Jindo") : default,
                        XaiverMeleeLivePolicy.CanGainNinkiFromMug(ninja.Ninki) ? dokumori : ninkiSpend,
                        !kassatsuActive && kassatsuRouteEnabled ? Around("Kassatsu") : default,
                        Target("Assassinate","Dream Within a Dream"), ninkiSpend);
                }
                break;

            case 34: // Samurai: keep Sen progression and only request named Iaijutsu results.
                var sam = Plugin.JobGauges.Get<SAMGauge>();
                var fugetsu = Remaining(1298);
                var fuka = Remaining(1299);
                var samAoeFinisher = XaiverMeleeLivePolicy.SamuraiAoeFinisher(fugetsu, fuka, sam.HasGetsu, sam.HasKa);
                ActionChoice SamAoeFinisher() => First(Around(samAoeFinisher),
                    Around(samAoeFinisher == "Oka" ? "Mangetsu" : "Oka"));
                if (gcd)
                {
                    action = First(Target("Tsubame-gaeshi","Kaeshi: Setsugekka","Tendo Kaeshi Setsugekka"),
                        Around("Tsubame-gaeshi","Kaeshi: Goken","Tendo Kaeshi Goken"), Target("Ogi Namikiri","Kaeshi: Namikiri"));
                    if (!action.IsValid && ((sam.HasGetsu && sam.HasKa && sam.HasSetsu) ||
                        (area && (sam.HasGetsu ? 1 : 0) + (sam.HasKa ? 1 : 0) + (sam.HasSetsu ? 1 : 0) >= 2)))
                        action = First(Target("Iaijutsu","Midare Setsugekka","Tendo Setsugekka"),
                            Around("Iaijutsu","Tenka Goken","Tendo Goken"));
                    if (!action.IsValid && !area && Remaining(1228,true) <= 3 &&
                        ((sam.HasGetsu ? 1 : 0) + (sam.HasKa ? 1 : 0) + (sam.HasSetsu ? 1 : 0)) == 1 &&
                        Resolve(m,"Iaijutsu",["Higanbana"]).Name == "Higanbana")
                        action = Target("Iaijutsu","Higanbana");
                    if (!action.IsValid && Remaining(1233) > 0)
                        action = area ? SamAoeFinisher() :
                            First(fugetsu == 0 ? Target("Gekko") : default, fuka == 0 ? Target("Kasha") : default,
                                !sam.HasGetsu ? Target("Gekko") : default, !sam.HasKa ? Target("Kasha") : default,
                                !sam.HasSetsu ? Target("Yukikaze") : default);
                    if (!action.IsValid)
                    {
                        if (area && Known("Fuga"))
                            action = Prev("Fuga","Fuko") && Known("Mangetsu")
                                ? SamAoeFinisher()
                                : First(Target("Fuga"), Around("Fuga","Fuko"));
                        else if (Prev("Jinpu") && Known("Gekko")) action = Target("Gekko");
                        else if (Prev("Shifu") && Known("Kasha")) action = Target("Kasha");
                        else if (Prev("Hakaze","Gyofu"))
                            action = First(fugetsu == 0 ? Target("Jinpu") : default, fuka == 0 ? Target("Shifu") : default,
                                !sam.HasGetsu ? Target("Jinpu") : default,
                                !sam.HasKa ? Target("Shifu") : default, !sam.HasSetsu ? Target("Yukikaze") : default, Target("Jinpu"));
                        else action = Target(firstName,"Gyofu");
                    }
                }
                else
                {
                    bool comboFinisherNext = area && Known("Fuga")
                        ? Prev("Fuga","Fuko") && (Enabled("Mangetsu") || Enabled("Oka"))
                        : Prev("Jinpu") && Enabled("Gekko") || Prev("Shifu") && Enabled("Kasha");
                    action = First(sam.Kenki >= 50 ? Target("Zanshin") : default, Target("Shoha"),
                        sam.Kenki <= 50 ? Around("Ikishoten") : default,
                        XaiverMeleeLivePolicy.CanUseSamuraiMeikyo(Remaining(1233) > 0, comboFinisherNext)
                            ? Around("Meikyo Shisui") : default,
                        XaiverMeleeLivePolicy.CanSpendSamuraiFillerKenki(sam.Kenki, Enabled("Zanshin") && Remaining(3855) > 0)
                        ? First(!area ? Target("Hissatsu: Senei") : default, Target("Hissatsu: Guren"),
                            area ? Around("Hissatsu: Kyuten") : Target("Hissatsu: Shinten")) : default);
                }
                break;

            case 39: // Reaper: own Death's Design and observed Soul/Shroud states.
                var reaper = Plugin.JobGauges.Get<RPRGauge>();
                var design = Remaining(2586, true);
                var designCanRefresh = Enabled("Shadow of Death") || (area && Enabled("Whorl of Death"));
                var hasSoulFinisher = Remaining(2587) > 0 || Remaining(3858) > 0;
                if (gcd)
                {
                    if (reaper.EnshroudedTimeRemaining > 0)
                    {
                        if (reaper.LemureShroud == 1 && Enabled("Communio"))
                        {
                            action = Target("Communio");
                            if (!action.IsValid) return; // Don't trade the enabled finisher for another Reaping.
                        }
                        else
                            action = First(area ? Target("Guillotine","Grim Reaping") : default,
                                Remaining(2591) > 0 ? Target("Gallows","Cross Reaping") : default,
                                Target("Gibbet","Void Reaping"), Target("Gallows","Cross Reaping"));
                    }
                    else
                    {
                        if (hasSoulFinisher)
                        {
                            action = First(area ? Target("Guillotine","Executioner's Guillotine") : default,
                                Remaining(2589) > 0 ? Target("Gallows","Executioner's Gallows") : default,
                                Target("Gibbet","Executioner's Gibbet"), Target("Gallows","Executioner's Gallows"));
                            if (!action.IsValid) return; // Other weaponskills erase the outstanding stack.
                        }
                        if (!action.IsValid && design < (reaper.Shroud >= 50 || Remaining(3905) > 0
                                ? XaiverMeleeLivePolicy.ReaperDesignFloorSeconds : 6f))
                            action = First(Area("Whorl of Death"), Target("Shadow of Death"));
                        if (!action.IsValid)
                            action = First(Target("Perfectio"), Target("Plentiful Harvest"));
                        if (!action.IsValid && reaper.Soul <= 50)
                            action = First(Area("Soul Scythe"), Target("Soul Slice"));
                        if (!action.IsValid)
                            action = area && Known("Spinning Scythe")
                                ? Prev("Spinning Scythe") && Known("Nightmare Scythe") ? Around("Nightmare Scythe") : Around("Spinning Scythe")
                                : Prev("Waxing Slice") && Known("Infernal Slice") ? Target("Infernal Slice") :
                                  Prev("Slice") && Known("Waxing Slice") ? Target("Waxing Slice") : Target(firstName);
                    }
                }
                else
                {
                    bool HasBuilderCharge(string name) => Enabled(name) && rows.TryGetValue(name, out var id) &&
                        m->GetCurrentCharges(id) > 0;
                    bool openerBuilder = lastWeaponskill is "Shadow of Death" or "Whorl of Death";
                    var arcane = XaiverMeleeLivePolicy.CanUseReaperArcaneCircle(design, designCanRefresh, openerBuilder,
                        reaper.Soul, HasBuilderCharge("Soul Slice") || (area && HasBuilderCharge("Soul Scythe")))
                        ? Around("Arcane Circle") : default;
                    var soulFiller = XaiverMeleeLivePolicy.CanSpendReaperFillerSoul(reaper.Soul,
                        CooldownLeft("Gluttony"), Enabled("Gluttony"))
                        ? First(area ? Target("Grim Swathe") : default,
                            Target("Blood Stalk","Unveiled Gibbet","Unveiled Gallows")) : default;
                    action = First(reaper.EnshroudedTimeRemaining > 0 ? Target("Sacrificium") : default,
                        reaper.VoidShroud >= 2 ? First(area ? Target("Grim Swathe","Lemure's Scythe") : default,
                            Target("Blood Stalk","Lemure's Slice")) : default,
                        arcane,
                        reaper.EnshroudedTimeRemaining == 0 && XaiverMeleeLivePolicy.CanStartReaperEnshroud(reaper.Shroud,
                            Remaining(3905), CooldownLeft("Arcane Circle"), Remaining(2599), designCanRefresh ? design : null,
                            hasSoulFinisher, Enabled("Perfectio") && Remaining(3860) > 0) ? Around("Enshroud") : default,
                        reaper.Soul >= 50 && reaper.EnshroudedTimeRemaining == 0 && !hasSoulFinisher
                            ? First(Target("Gluttony"), soulFiller) : default);
                }
                break;

            case 41: // Viper: follow only known client-adjusted branches.
                var viper = Plugin.JobGauges.Get<VPRGauge>();
                var hunters = Remaining(3668);
                var swift = Remaining(3669);
                var hunterRoute = area && Known("Steel Maw") ? "Hunter's Bite" : "Hunter's Sting";
                var swiftRoute = area && Known("Reaving Maw") ? "Swiftskin's Bite" : "Swiftskin's Sting";
                if (gcd)
                {
                    if (viper.AnguineTribute > 0)
                    {
                        var expected = XaiverMeleeLivePolicy.ViperTributeAction(actor.Level, viper.AnguineTribute);
                        if (expected is null) return;
                        if (expected == "Ouroboros")
                            action = Target("Reawaken", expected);
                        else
                        {
                            var roots = new[] { "Steel Fangs","Reaving Fangs","Hunter's Coil","Swiftskin's Coil",
                                "Steel Maw","Reaving Maw","Hunter's Den","Swiftskin's Den" };
                            action = roots.Select(root => Target(root, expected))
                                .FirstOrDefault(candidate => candidate.IsValid && candidate.Name == expected);
                        }
                        if (action.Name != expected) return;
                    }
                    var dread = viper.DreadCombo;
                    var inVice = dread is DreadCombo.Dreadwinder or DreadCombo.HuntersCoil or
                        DreadCombo.SwiftskinsCoil or DreadCombo.PitOfDread or DreadCombo.HuntersDen or DreadCombo.SwiftskinsDen;
                    if (!action.IsValid && inVice)
                    {
                        var hunter = dread switch
                        {
                            DreadCombo.Dreadwinder or DreadCombo.SwiftskinsCoil => Target("Hunter's Coil"),
                            DreadCombo.PitOfDread or DreadCombo.SwiftskinsDen => Around("Hunter's Den"),
                            _ => default,
                        };
                        var swiftskin = dread switch
                        {
                            DreadCombo.Dreadwinder or DreadCombo.HuntersCoil => Target("Swiftskin's Coil"),
                            DreadCombo.PitOfDread or DreadCombo.HuntersDen => Around("Swiftskin's Den"),
                            _ => default,
                        };
                        action = XaiverMeleeLivePolicy.PreferViperSwift(hunters, swift)
                            ? First(swiftskin, hunter) : First(hunter, swiftskin);
                    }
                    if (!action.IsValid && !inVice && XaiverMeleeLivePolicy.CanStartViperReawaken(viper.SerpentOffering,
                        Remaining(3671), CooldownLeft("Serpent's Ire"), Enabled(hunterRoute) ? hunters : null,
                        Enabled(swiftRoute) ? swift : null))
                        action = Around("Reawaken");
                    var coilCap = actor.Level >= 88 ? 3 : 2;
                    if (!action.IsValid && !inVice && viper.RattlingCoilStacks >= coilCap) action = Target("Uncoiled Fury");
                    if (!action.IsValid && XaiverMeleeLivePolicy.CanStartViperVice(inVice,
                        viper.SerpentOffering, viper.RattlingCoilStacks, coilCap))
                    {
                        bool aoeVice = area && Enabled("Vicepit");
                        var root = Resolve(m, aoeVice ? "Vicepit" : "Vicewinder", []);
                        var on = aoeVice ? Self : enemy;
                        if (root.IsValid && m->GetCurrentCharges(root.Id) > 0 &&
                            m->GetActionStatus(ActionType.Action, root.Id, on, false) == 0)
                            action = root with { Target = on };
                    }
                    if (!action.IsValid)
                    {
                        var a = area && Known("Steel Maw")
                            ? Around("Steel Maw","Hunter's Bite","Jagged Maw","Bloodied Maw")
                            : Target("Steel Fangs","Hunter's Sting","Flanksting Strike","Flanksbane Fang","Hindsting Strike","Hindsbane Fang");
                        var b = area && Known("Reaving Maw")
                            ? Around("Reaving Maw","Swiftskin's Bite","Jagged Maw","Bloodied Maw")
                            : Target("Reaving Fangs","Swiftskin's Sting","Flanksting Strike","Flanksbane Fang","Hindsting Strike","Hindsbane Fang");
                        var aCombo = a.IsValid && a.Name is not ("Steel Fangs" or "Steel Maw");
                        var bCombo = b.IsValid && b.Name is not ("Reaving Fangs" or "Reaving Maw");
                        if (aCombo && bCombo && b.Name == swiftRoute && a.Name == hunterRoute &&
                            swift < XaiverMeleeLivePolicy.ViperBuffFloorSeconds && swift <= hunters) action = b;
                        else if (aCombo) action = a;
                        else if (bCombo) action = b;
                        else if (Remaining(3772) > 0 || Prev("Steel Fangs","Steel Maw")) action = First(b, a);
                        else action = First(a, b);
                    }
                }
                else
                {
                    var twinfang = First(Target("Twinfang","Twinfang Bite","Uncoiled Twinfang"),
                        Around("Twinfang","Twinfang Thresh"));
                    var twinblood = First(Target("Twinblood","Twinblood Bite","Uncoiled Twinblood"),
                        Around("Twinblood","Twinblood Thresh"));
                    var twinbloodEnhanced = Remaining(3658) > 0 || Remaining(3660) > 0;
                    var ire = XaiverMeleeLivePolicy.CanUseViperSerpentIre(viper.RattlingCoilStacks, actor.Level >= 88 ? 3 : 2,
                        Enabled("Uncoiled Fury"), viper.AnguineTribute > 0, Remaining(3671) > 0)
                        ? Around("Serpent's Ire") : default;
                    action = First(Target("Serpent's Tail","Death Rattle","First Legacy","Second Legacy","Third Legacy","Fourth Legacy"),
                        Around("Serpent's Tail","Last Lash"), twinbloodEnhanced ? twinblood : twinfang,
                        twinbloodEnhanced ? twinfang : twinblood, ire);
                }
                break;
        }

        if (gcd && !action.IsValid)
        {
            var fallback = job switch
            {
                20 => First(Area("Arm of the Destroyer","Shadow of the Destroyer"), Target(firstName,"Leaping Opo")),
                22 => First(area ? Target("Doom Spike","Draconian Fury") : default, Target(firstName,"Raiden Thrust")),
                30 => First(Area("Death Blossom"), Target(firstName)),
                34 => First(area ? First(Target("Fuga"), Around("Fuga","Fuko")) : default, Target(firstName,"Gyofu")),
                39 => First(Area("Spinning Scythe"), Target(firstName)),
                41 when Plugin.JobGauges.Get<VPRGauge>().AnguineTribute == 0 =>
                    First(Area("Steel Maw"), Target(firstName)),
                _ => default,
            };
            action = fallback;
        }
        // Jump-style attacks need extra headroom rather than assuming the normal weave lock.
        float actionLock = action.Name is "Jump" or "High Jump" ? 0.85f : 0.65f;
        if (action.IsValid && (!weave || XaiverWeaveBudget.CanWeave(weavesUsed, remaining, shortGcd,
                m->AnimationLock, actionLock)) &&
            Submit(m, action, weave ? XaiverWeaveBudget.RetryMilliseconds : 600))
        {
            if (weave) weavesUsed++;
            else if (gcd) weavesUsed = 0;
            if (gcd)
            {
                lastWeaponskill = action.Name;
                lastWeaponskillId = action.Id;
                lastWeaponskillAt = now;
            }
            if (job == 30 && action.Name is ("Trick Attack" or "Kunai's Bane")) ClearSuitonBurst();
        }
    }

    private unsafe ActionChoice Resolve(ActionManager* m, string baseName, string[] upgrades)
    {
        if (!rows.TryGetValue(baseName, out var row)) return default;
        var adjusted = m->GetAdjustedActionId(row);
        if (!Plugin.AllowsSkill(row, adjusted)) return default;
        if (adjusted == row) return new(row, 0, baseName);
        foreach (var name in upgrades)
            if (rows.TryGetValue(name, out var allowed) && allowed == adjusted) return new(adjusted, 0, name);
        return default;
    }

    private unsafe ActionChoice Ready(ActionManager* m, ulong target, string name, string[] upgrades)
    {
        var action = Resolve(m, name, upgrades);
        return action.IsValid && m->GetActionStatus(ActionType.Action, action.Id, target) == 0
            ? action with { Target = target } : default;
    }

    private unsafe bool Submit(ActionManager* m, ActionChoice action, long delay)
    {
        if (!action.IsValid || !Plugin.AllowsSkill(action.Id) || !m->UseAction(ActionType.Action, action.Id, action.Target)) return false;
        nextAttempt = Environment.TickCount64 + delay;
        Plugin.Trace.Accepted(action.Id, action.Name, Environment.TickCount64);
        Status = $"已送出：{UiZhTw.Label(action.Name)}";
        return true;
    }

    private readonly record struct ActionChoice(uint Id, ulong Target, string Name)
    {
        public bool IsValid => Id != 0;
    }
}
