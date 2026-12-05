namespace XaiverRotation.Engine;

public enum XaiverPvpExercise { Burst, Pressure, GuardedTarget, Tempo }
public enum XaiverPvpPracticeKind { Setup, FollowUp, Control, Defense, Filler, Wildfire, BlazingShot, Finisher, Finale }

/// <summary>Teaching model, not a game timing or damage calculator. Inputs are synthetic only.</summary>
public sealed partial class XaiverPvpPractice
{
    public const int Duration = 24;
    public const int GcdBeats = 3;
    public const int MaxWeaves = 2;
    public const int ResourceCap = 100;
    public enum Slot { Gcd, Ogcd, IndependentWeaponskill }
    public sealed record Mechanic(string Resource, string Window, int Initial, int Cost, int Gain,
        Slot SetupSlot, Slot FollowSlot, Slot ControlSlot);
    public readonly record struct Snapshot(int Time, int Health, int Resource, int GcdRemaining,
        int Weaves, int WindowRemaining, bool Guarded, bool Incoming, bool Interruptible, int BarrierRemaining, int ChargeStacks, int OverheatRemaining, int WildfireRemaining, int ComboRemaining, XaiverPvpPracticeKind? PendingCombo);
    public sealed record Move(string Name, XaiverPvpPracticeKind Kind, int Reuse, Slot Timing = Slot.Gcd, bool IgnoresGuard = false);
    public sealed record Option(Move Move, bool Available, string Why);
    public sealed record Beat(int Time, int HealthBefore, bool TargetGuarded, string? Action, string Why, int TargetPoints)
    {
        public Snapshot Before { get; init; }
        public Snapshot After { get; init; }
        public Slot? Timing { get; init; }
        public XaiverPvpPracticeKind? Kind { get; init; }
    }
    private enum Focus { Chain, Intercept, Stabilize }
    private sealed record Profile(Move Setup, Move FollowUp, Move Control, Move Defense, Move Filler,
        Focus Priority, int SetupDelay, int SafetyThreshold, string Lesson);
    private static Profile Job(string setup, string follow, string control, string defense, string filler,
        Focus priority, string lesson, int delay = 1, int safety = 72, int reuse = 8) =>
        new(new(setup, XaiverPvpPracticeKind.Setup, reuse), new(follow, XaiverPvpPracticeKind.FollowUp, 3),
            new(control, XaiverPvpPracticeKind.Control, 7), new(defense, XaiverPvpPracticeKind.Defense, 9),
            new(filler, XaiverPvpPracticeKind.Filler, 2), priority, delay, safety, lesson);

    private sealed record JobRules(Profile Profile, Mechanic Mechanic, Move[]? ComboExtensions = null);

    // Per-job synthetic rules are in Jobs/<job>/PvP.cs, separate from PvE.
    private static readonly IReadOnlyDictionary<uint, JobRules> Rules = new Dictionary<uint, JobRules>
    {
        [19] = BuildPLDPvP(),
        [21] = BuildWARPvP(),
        [32] = BuildDRKPvP(),
        [37] = BuildGNBPvP(),
        [24] = BuildWHMPvP(),
        [28] = BuildSCHPvP(),
        [33] = BuildASTPvP(),
        [40] = BuildSGEPvP(),
        [20] = BuildMNKPvP(),
        [22] = BuildDRGPvP(),
        [30] = BuildNINPvP(),
        [34] = BuildSAMPvP(),
        [39] = BuildRPRPvP(),
        [41] = BuildVPRPvP(),
        [23] = BuildBRDPvP(),
        [31] = BuildMCHPvP(),
        [38] = BuildDNCPvP(),
        [25] = BuildBLMPvP(),
        [27] = BuildSMNPvP(),
        [35] = BuildRDMPvP(),
        [42] = BuildPCTPvP(),
    };

    private const uint Machinist = 31;
    private const int ChargesForOverheat = 3;
    private const int HeatWindow = 7;
    private const int WildfireWindow = 6;
    private readonly Profile profile;
    private readonly bool isMachinist;
    private readonly Move[] moves;
    private readonly Move[] extension;
    private readonly Move followMove;
    private Move? pending;
    private int comboUntil;
    private readonly Dictionary<XaiverPvpPracticeKind, int> readyAt = new();
    private int gcdReadyAt;
    private int weaves;
    private int setupUntil;
    private int followUpAt;
    private int barrierUntil;
    private int controlledUntil;
    private int chargeStacks, overheatUntil, wildfireUntil;

    public XaiverPvpPractice(uint job, XaiverPvpExercise exercise)
    {
        if (!Rules.TryGetValue(job, out var rules)) throw new ArgumentOutOfRangeException(nameof(job));
        if (!Enum.IsDefined(exercise)) throw new ArgumentOutOfRangeException(nameof(exercise));
        var p = rules.Profile;
        profile = p;
        isMachinist = job == Machinist;
        JobMechanic = rules.Mechanic;
        Resource = JobMechanic.Initial;
        extension = rules.ComboExtensions ?? [];
        followMove = p.FollowUp with { Timing = JobMechanic.FollowSlot, IgnoresGuard = job is 35 or 41 };
        moves = [p.Setup with { Timing = JobMechanic.SetupSlot, IgnoresGuard = job == 35 }, followMove,
            p.Control with { Timing = JobMechanic.ControlSlot }, p.Defense with { Timing = Slot.Ogcd }, p.Filler, ..extension];
        if (isMachinist)
            moves = [..moves, new("Wildfire", XaiverPvpPracticeKind.Wildfire, 12, Slot.Ogcd),
                new("Blazing Shot", XaiverPvpPracticeKind.BlazingShot, 2, Slot.IndependentWeaponskill)];
        Exercise = exercise;
        Health = exercise == XaiverPvpExercise.Pressure ? 57 : 100;
    }

    public Mechanic JobMechanic { get; }
    public int Resource { get; private set; }
    public Snapshot State => new(Time, Health, Resource, Math.Max(0, gcdReadyAt - Time),
        Time < gcdReadyAt ? weaves : 0, Math.Max(0, setupUntil - Time), TargetGuarded, Incoming, TempoWindow,
        Math.Max(0, barrierUntil - Time), chargeStacks, Math.Max(0, overheatUntil - Time),
        Math.Max(0, wildfireUntil - Time), Math.Max(0, comboUntil - Time), NextComboMove?.Kind);
    public XaiverPvpExercise Exercise { get; }
    public int Time { get; private set; }
    public int Health { get; private set; }
    public int TargetScore { get; private set; }
    public bool Finished => Time >= Duration || Health == 0;
    public bool TargetGuarded => GuardedAt(Time);
    public bool Incoming => Exercise == XaiverPvpExercise.Pressure && Time % 5 is 0 or 1;
    public bool SetupActive => Time < setupUntil;
    public bool TempoWindow => Exercise == XaiverPvpExercise.Tempo ? Time % 6 is 0 or 1 : Time % 7 == 4;
    public string Lesson => profile.Lesson;
    public Move? NextComboMove => Time < comboUntil ? pending : null;
    public int DemoChainLength => 2 + extension.Length;

    private int EarliestHit(Move move, int from, int until, int gcd)
    {
        var next = Math.Max(from, readyAt.GetValueOrDefault(move.Kind));
        if (move.Timing == Slot.Gcd) next = Math.Max(next, gcd);
        for (var beat = next; beat < Math.Min(until, Duration); beat++)
            if (move.IgnoresGuard || !GuardedAt(beat)) return beat;
        return -1;
    }

    private bool FollowUpFits()
    {
        var gcd = JobMechanic.SetupSlot == Slot.Gcd ? Time + GcdBeats : gcdReadyAt;
        var t = EarliestHit(followMove, Time + profile.SetupDelay, Time + WindowLength, gcd);
        if (t < 0) return false;
        if (JobMechanic.FollowSlot == Slot.Gcd) gcd = t + GcdBeats;
        foreach (var tail in extension)
        {
            t = EarliestHit(tail, t + 1, t + WindowLength, gcd);
            if (t < 0) return false;
            if (tail.Timing == Slot.Gcd) gcd = t + GcdBeats;
        }
        return true;
    }

    private const int WindowLength = 6;

    private bool GuardedAt(int time) => Exercise == XaiverPvpExercise.GuardedTarget && (time % 8 is >= 1 and <= 3);

    private bool Overheated => Time < overheatUntil;
    private bool WildfireActive => Time < wildfireUntil;
    private bool CanPairWildfire()
    {
        var next = Math.Max(Time + 1, readyAt.GetValueOrDefault(XaiverPvpPracticeKind.BlazingShot));
        var last = Math.Min(Duration, Math.Min(overheatUntil, Time + WildfireWindow));
        return next < last && Enumerable.Range(next, last - next).Any(t => !GuardedAt(t));
    }

    public IReadOnlyList<Option> Options() => moves.Select(Evaluate).ToArray();

    private Option Evaluate(Move move)
    {
        if (Finished) return new(move, false, "演練已結束");
        var remaining = readyAt.GetValueOrDefault(move.Kind) - Time;
        if (remaining > 0) return new(move, false, $"模擬冷卻剩 {remaining} 回合");
        if (move.Timing == Slot.Gcd && Time < gcdReadyAt)
            return new(move, false, $"共通冷卻剩 {gcdReadyAt - Time} 回合");
        if (move.Timing != Slot.Gcd && Time < gcdReadyAt && weaves >= MaxWeaves)
            return new(move, false, "本次 GCD 的插入額度已滿");
        if (move.Kind == XaiverPvpPracticeKind.Setup)
        {
            if (SetupActive || NextComboMove is not null) return new(move, false, "不可覆蓋尚未結束的接技窗口");
            if (Resource < JobMechanic.Cost)
                return new(move, false, $"{JobMechanic.Resource}不足（需要 {JobMechanic.Cost}）");
        }
        if (move.Kind == XaiverPvpPracticeKind.FollowUp)
        {
            if (!SetupActive) return new(move, false, "需要先做本情境的起手");
            if (Time < followUpAt) return new(move, false, $"後續條件尚差 {followUpAt - Time} 回合");
        }
        if (move.Kind is XaiverPvpPracticeKind.Finisher or XaiverPvpPracticeKind.Finale &&
            NextComboMove?.Kind != move.Kind)
            return new(move, false, "需要先命中上一段連段");
        if (isMachinist && Overheated && move.Kind == XaiverPvpPracticeKind.Filler)
            return new(move, false, "過熱時：充能射擊已換成烈焰彈");
        if (move.Kind is XaiverPvpPracticeKind.Wildfire or XaiverPvpPracticeKind.BlazingShot)
        {
            if (!Overheated) return new(move, false, "需要先累積充能以進入模擬過熱");
            if (SetupActive) return new(move, false, "分析生效中，先完成工具接技");
            if (move.Kind == XaiverPvpPracticeKind.Wildfire && WildfireActive)
                return new(move, false, "模擬野火仍生效");
        }
        return new(move, true, move.Kind switch
        {
            XaiverPvpPracticeKind.Defense => Incoming ? "有來襲壓力，先保命" : "保命技能可用，非高壓時可留著",
            XaiverPvpPracticeKind.Control => TempoWindow ? "對手露出施壓時機" : "可選擇施壓，沒有額外時機加成",
            XaiverPvpPracticeKind.FollowUp or XaiverPvpPracticeKind.Finisher or XaiverPvpPracticeKind.Finale =>
                TargetGuarded && move.IgnoresGuard ? "本段可穿透防禦，繼續連段" :
                TargetGuarded ? "目標防禦中，接技效益較低" : "趁連段窗口仍在，銜接後續",
            XaiverPvpPracticeKind.Setup => TargetGuarded && !move.IgnoresGuard ? "防禦窗口中，通常先留起手" :
                !FollowUpFits() ? "後續來不及銜接，建議留起手" : "開啟本情境的接技窗口",
            XaiverPvpPracticeKind.Wildfire => CanPairWildfire() ? "趁過熱先掛野火，準備接烈焰彈" : "剩餘過熱時間不足以接烈焰彈",
            XaiverPvpPracticeKind.BlazingShot => WildfireActive ? "烈焰彈命中模擬野火窗口" : "使用即將到期的過熱窗口",
            _ => TargetGuarded ? "只用填充，保留重要技能" : "用基本技能銜接"
        });
    }

    public Option? Suggest()
    {
        var available = Options().Where(o => o.Available).ToArray();
        Option? Pick(XaiverPvpPracticeKind kind) => available.FirstOrDefault(o => o.Move.Kind == kind);
        var defense = Pick(XaiverPvpPracticeKind.Defense);
        Option? IfCanHit(XaiverPvpPracticeKind kind) => Pick(kind) is { } option &&
            (!TargetGuarded || option.Move.IgnoresGuard) ? option : null;
        var follow = IfCanHit(XaiverPvpPracticeKind.FollowUp);
        var nextCombo = NextComboMove;
        var finishing = nextCombo is null ? null : IfCanHit(nextCombo.Kind);
        var pressure = TempoWindow && !TargetGuarded ? Pick(XaiverPvpPracticeKind.Control) : null;
        var setup = IfCanHit(XaiverPvpPracticeKind.Setup);
        if (setup is not null && !FollowUpFits()) setup = null;
        // Reserve the GCD if a filler would delay the next valid combo action.
        var upcoming = nextCombo ?? (SetupActive ? followMove : null);
        var reserveGcd = upcoming is { Timing: Slot.Gcd } &&
            EarliestHit(upcoming, nextCombo is null ? Math.Max(Time, followUpAt) : Time,
                Math.Min(Time + GcdBeats, nextCombo is null ? setupUntil : comboUntil), gcdReadyAt) >= 0;
        if (reserveGcd && pressure?.Move.Timing == Slot.Gcd) pressure = null;
        if (Incoming && Health < profile.SafetyThreshold && defense is not null) return defense;
        if (profile.Priority == Focus.Stabilize && Incoming && Time >= barrierUntil && defense is not null)
            return defense with { Why = "此職的示範優先穩住承壓，保留後續窗口" };
        if (finishing is not null) return finishing;
        if (isMachinist && !TargetGuarded)
        {
            if (CanPairWildfire() && Pick(XaiverPvpPracticeKind.Wildfire) is { } wildfire) return wildfire;
            if (Pick(XaiverPvpPracticeKind.BlazingShot) is { } blazing) return blazing;
            // An early Analysis would disable both heat buttons, displacing a still-usable burst.
            if (Overheated && readyAt.GetValueOrDefault(XaiverPvpPracticeKind.BlazingShot) < overheatUntil)
                setup = null;
        }
        if (profile.Priority == Focus.Intercept && pressure is not null && (!SetupActive || setupUntil - Time >= 2))
            return pressure with { Why = "此職的示範先把握干擾時機，再安排接技" };
        if (profile.Priority == Focus.Chain && setup is not null && pressure is not null)
            return setup with { Why = "此職的示範優先保住完整接技窗口" };
        var filler = Pick(XaiverPvpPracticeKind.Filler);
        if (reserveGcd) filler = null;
        return follow ?? pressure ?? setup ?? filler;
    }

    public Beat? StepDemo()
    {
        var choice = Suggest();
        return choice is null ? Wait() : Advance(choice.Move, choice.Why);
    }

    public Beat? Wait() => Finished ? null : Advance(null, WaitReason);
    public string WaitReason => TargetGuarded ? "保留重要技能，等待防禦消失" :
        State.GcdRemaining > 0 ? $"等共通冷卻：還有 {State.GcdRemaining} 回合" :
        SetupActive && Time < followUpAt ? "保留 GCD，等待後續技能就緒" : "等待下一個可用窗口";

    public Beat? Play(XaiverPvpPracticeKind kind)
    {
        var choice = Options().FirstOrDefault(o => o.Move.Kind == kind && o.Available);
        return choice is null ? null : Advance(choice.Move, choice.Why);
    }

    private Beat Advance(Move? move, string why)
    {
        var points = move?.Kind switch
        {
            XaiverPvpPracticeKind.FollowUp => 6,
            XaiverPvpPracticeKind.Finisher => 7,
            XaiverPvpPracticeKind.Finale => 8,
            XaiverPvpPracticeKind.Control => TempoWindow ? 4 : 1,
            XaiverPvpPracticeKind.Filler => 2,
            XaiverPvpPracticeKind.BlazingShot => WildfireActive ? 5 : 3,
            _ => 0
        };
        if (TargetGuarded && move?.IgnoresGuard != true) points /= 2;
        var before = State;
        TargetScore += points;
        if (move is not null)
        {
            readyAt[move.Kind] = Time + move.Reuse;
            if (move.Timing == Slot.Gcd)
            {
                gcdReadyAt = Time + GcdBeats;
                weaves = 0;
            }
            else if (Time < gcdReadyAt) weaves++;
            if (move.Kind == XaiverPvpPracticeKind.Filler)
            {
                Resource = Math.Min(ResourceCap, Resource + JobMechanic.Gain);
                if (isMachinist && !Overheated && ++chargeStacks == ChargesForOverheat)
                {
                    chargeStacks = 0;
                    // The filler starts the effect after its own action beat.
                    overheatUntil = Time + 1 + HeatWindow;
                }
            }
            switch (move.Kind)
            {
                case XaiverPvpPracticeKind.Setup:
                    Resource -= JobMechanic.Cost;
                    setupUntil = Time + WindowLength;
                    followUpAt = Time + profile.SetupDelay;
                    break;
                case XaiverPvpPracticeKind.FollowUp:
                    setupUntil = 0;
                    QueueCombo(0);
                    break;
                case XaiverPvpPracticeKind.Finisher: QueueCombo(1); break;
                case XaiverPvpPracticeKind.Finale: QueueCombo(2); break;
                case XaiverPvpPracticeKind.Wildfire: wildfireUntil = Time + WildfireWindow; break;
                case XaiverPvpPracticeKind.Control when !TargetGuarded: controlledUntil = Time + 2; break;
                case XaiverPvpPracticeKind.Defense:
                    barrierUntil = Time + 2;
                    Health = Math.Min(100, Health + 24);
                    break;
            }
        }
        if (Incoming && Time >= controlledUntil)
            Health = Math.Max(0, Health - (Time < barrierUntil ? 4 : 13));
        else
            Health = Math.Min(100, Health + 3);
        Time++;
        return new(before.Time, before.Health, before.Guarded, move?.Name, why, points)
        {
            Before = before, After = State, Timing = move?.Timing, Kind = move?.Kind
        };
    }

    private void QueueCombo(int index)
    {
        pending = index < extension.Length ? extension[index] : null;
        comboUntil = pending is null ? 0 : Time + WindowLength;
    }

}
