namespace XaiverRotation.Engine;

public enum XaiverPvpExercise { Burst, Pressure, GuardedTarget, Tempo }
public enum XaiverPvpPracticeKind { Setup, FollowUp, Control, Defense, Filler, Wildfire, BlazingShot }

/// <summary>Teaching model, not a game timing or damage calculator. Inputs are synthetic only.</summary>
public sealed class XaiverPvpPractice
{
    public const int Duration = 24;
    public const int GcdBeats = 3;
    public const int MaxWeaves = 2;
    public const int ResourceCap = 100;
    public enum Slot { Gcd, Ogcd, IndependentWeaponskill }
    public sealed record Mechanic(string Resource, string Window, int Initial, int Cost, int Gain,
        Slot SetupSlot, Slot FollowSlot, Slot ControlSlot);
    public readonly record struct Snapshot(int Time, int Health, int Resource, int GcdRemaining,
        int Weaves, int WindowRemaining, bool Guarded, bool Incoming, bool Interruptible, int BarrierRemaining, int ChargeStacks, int OverheatRemaining, int WildfireRemaining);
    public sealed record Move(string Name, XaiverPvpPracticeKind Kind, int Reuse, Slot Timing = Slot.Gcd);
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

    // These are curated teaching pairs and opportunities, not automatic combat priorities.
    // Reuse values and setup windows belong only to the scenario.
    private static readonly IReadOnlyDictionary<uint, Profile> Profiles = new Dictionary<uint, Profile>
    {
        [19] = Job("Imperator", "Confiteor", "Shield Smite", "Holy Sheltron", "Fast Blade", Focus.Stabilize, "注意防守與悔罪就緒的接技窗口。", delay: 1, safety: 76),
        [21] = Job("Primal Rend", "Primal Ruination", "Blota", "Bloodwhetting", "Heavy Swing", Focus.Intercept, "練習用牽制準備崩裂後的爆發，不把兩段一起耗在防禦上。", delay: 1, safety: 70),
        [32] = Job("Salted Earth", "Salt and Darkness", "Plunge", "The Blackest Night", "Hard Slash", Focus.Stabilize, "先處理承壓，再考慮腐穢大地的後續。", delay: 1, safety: 79),
        [37] = Job("Gnashing Fang", "Savage Claw", "Rough Divide", "Heart of Corundum", "Keen Edge", Focus.Chain, "烈牙開始後先完成可用連段，不任意改選其他技。", delay: 1, safety: 69),
        [24] = Job("Seraph Strike", "Glare IV", "Miracle of Nature", "Aquaveil", "Glare III", Focus.Stabilize, "承壓時先留意水流幕；後續攻擊不能取代保命。", delay: 1, safety: 81),
        [28] = Job("Biolysis", "Deployment Tactics", "Chain Stratagem", "Adloquium", "Broil IV", Focus.Stabilize, "練習權衡鼓舞與蠱毒的展開時機。", delay: 1, safety: 79),
        [33] = Job("Macrocosmos", "Microcosmos", "Gravity II", "Aspected Benefic", "Fall Malefic", Focus.Stabilize, "先保命，再依情境銜接大宇宙與小宇宙。", delay: 2, safety: 83),
        [40] = Job("Eukrasia", "Eukrasian Dosis III", "Phlegma III", "Kardia", "Dosis III", Focus.Chain, "先均衡，再用相應的均衡法術，別跳過準備步驟。", delay: 1, safety: 76),
        [20] = Job("Leaping Opo", "Rising Raptor", "Demolish", "Guard", "Dragon Kick", Focus.Chain, "以連段銜接為主，先完成短窗口的後續。", delay: 1, safety: 66),
        [22] = Job("Geirskogul", "Nastrond", "Horrid Roar", "Elusive Jump", "Raiden Thrust", Focus.Intercept, "即將受壓時可視情境先拉開，保持後續出手空間。", delay: 1, safety: 73),
        [30] = Job("Three Mudra", "Hyosho Ranryu", "Forked Raiju", "Huton", "Spinning Edge", Focus.Intercept, "在適合的時機先牽制，再用三印起手；延誤不能重複消耗窗口。", delay: 1, safety: 68),
        [34] = Job("Ogi Namikiri", "Kaeshi: Namikiri", "Mineuchi", "Hissatsu: Chiten", "Yukikaze", Focus.Intercept, "收招和牽制衝突時，練習看情境決定優先順序。", delay: 1, safety: 72),
        [39] = Job("Grim Swathe", "Executioner's Guillotine", "Death Warrant", "Arcane Crest", "Slice", Focus.Chain, "夜遊魂切割開啟處刑人斷頭台；死亡令狀不會解鎖大靈魂現。", delay: 1, safety: 71),
        [41] = Job("Uncoiled Fury", "Uncoiled Twinfang", "Sanguine Feast", "Bloodbath", "Steel Fangs", Focus.Chain, "飛蛇後續就緒優先銜接，不拿它填掉防禦回合。", delay: 1, safety: 67, reuse: 6),
        [23] = Job("Apex Arrow", "Blast Arrow", "Silent Nocturne", "The Warden's Paean", "Powerful Shot", Focus.Intercept, "先看有沒有干擾機會，再銜接絕峰箭的後續。", delay: 1, safety: 75),
        [31] = Job("Analysis", "Drill", "Air Anchor", "Guard", "Blast Charge", Focus.Chain, "分析前先確認後續鑽頭來得及接，不在防禦時空耗起手。", delay: 1, safety: 72, reuse: 6),
        [38] = Job("Honing Dance", "Honing Ovation", "Starfall Dance", "Curing Waltz", "Cascade", Focus.Stabilize, "刃舞先累積演練節奏，再選結束技；承壓時可優先保命。", delay: 2, safety: 78),
        [25] = Job("Fire", "Fire III", "Lethargy", "Guard", "Blizzard", Focus.Chain, "火炎先開啟星極火，才接爆炎；火星不屬於這段基本連段。", delay: 1, safety: 74),
        [27] = Job("Crimson Cyclone", "Crimson Strike", "Slipstream", "Radiant Aegis", "Ruin III", Focus.Intercept, "把接技和施壓窗口分開；沒準備好時用基本法術銜接。", delay: 1, safety: 75),
        [35] = Job("Enchanted Riposte", "Enchanted Zwerchhau", "Vice of Thorns", "Forte", "Jolt III", Focus.Chain, "近戰變招中先接完可用後續，避免重新起手蓋掉窗口。", delay: 1, safety: 73),
        [42] = Job("Subtractive Palette", "Comet in Black", "Comet", "Tempera Coat", "Fire in Red", Focus.Chain, "練習確認減色後的後續狀態，保留自身護盾處理壓力。", delay: 1, safety: 77),
    };

    // Fictional encounter budgets and slot classifications, not a mapping to a patch's action IDs.
    private static readonly IReadOnlyDictionary<uint, Mechanic> Mechanics = new Dictionary<uint, Mechanic>
    {
        [19] = new("誓約", "悔罪就緒", 60, 45, 18, Slot.Gcd, Slot.Gcd, Slot.Ogcd),
        [21] = new("鬥志", "原初的崩裂後續", 65, 50, 21, Slot.Gcd, Slot.Gcd, Slot.Ogcd),
        [32] = new("暗血", "腐穢大地持續中", 55, 40, 16, Slot.Ogcd, Slot.Ogcd, Slot.Ogcd),
        [37] = new("彈匣", "烈牙連段中", 55, 50, 25, Slot.Gcd, Slot.Gcd, Slot.Ogcd),
        [24] = new("治癒能量", "強化閃耀就緒", 60, 45, 18, Slot.Ogcd, Slot.Gcd, Slot.Ogcd),
        [28] = new("戰術靈氣", "蠱毒可展開", 55, 35, 14, Slot.Gcd, Slot.Ogcd, Slot.Ogcd),
        [33] = new("星力", "大宇宙持續中", 60, 50, 16, Slot.Gcd, Slot.Ogcd, Slot.Gcd),
        [40] = new("均衡能量", "均衡生效", 55, 40, 17, Slot.Ogcd, Slot.Gcd, Slot.Gcd),
        [20] = new("鬥氣", "身形連段中", 55, 35, 19, Slot.Gcd, Slot.Gcd, Slot.Gcd),
        [22] = new("龍血", "紅龍血持續中", 60, 45, 17, Slot.Ogcd, Slot.Ogcd, Slot.Ogcd),
        [30] = new("印能", "強化忍術就緒", 65, 50, 20, Slot.Ogcd, Slot.Gcd, Slot.Gcd),
        [34] = new("劍意", "返技就緒", 65, 50, 18, Slot.Gcd, Slot.Gcd, Slot.Ogcd),
        [39] = new("靈魂", "處刑人斷頭台就緒", 60, 50, 21, Slot.Ogcd, Slot.Gcd, Slot.Ogcd),
        [41] = new("蛇魂", "飛蛇後續就緒", 60, 50, 22, Slot.Gcd, Slot.Ogcd, Slot.Ogcd),
        [23] = new("靈魂之聲", "爆破箭就緒", 65, 50, 20, Slot.Gcd, Slot.Gcd, Slot.Ogcd),
        [31] = new("熱量", "分析生效", 55, 50, 23, Slot.Ogcd, Slot.Gcd, Slot.Gcd),
        [38] = new("舞步能量", "刃舞終結就緒", 60, 45, 19, Slot.Gcd, Slot.Gcd, Slot.Gcd),
        [25] = new("火焰魔力", "星極火", 60, 50, 24, Slot.Gcd, Slot.Gcd, Slot.Ogcd),
        [27] = new("以太", "深紅接技就緒", 60, 45, 18, Slot.Gcd, Slot.Gcd, Slot.Gcd),
        [35] = new("雙色魔元", "魔法劍連段中", 65, 50, 23, Slot.Gcd, Slot.Gcd, Slot.Ogcd),
        [42] = new("調色能量", "減色混合中", 60, 50, 22, Slot.Ogcd, Slot.Gcd, Slot.Gcd),
    };

    private const uint Machinist = 31;
    private const int ChargesForOverheat = 3;
    private const int HeatWindow = 7;
    private const int WildfireWindow = 6;
    private readonly Profile profile;
    private readonly bool isMachinist;
    private readonly Move[] moves;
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
        if (!Profiles.TryGetValue(job, out var p)) throw new ArgumentOutOfRangeException(nameof(job));
        if (!Enum.IsDefined(exercise)) throw new ArgumentOutOfRangeException(nameof(exercise));
        profile = p;
        isMachinist = job == Machinist;
        JobMechanic = Mechanics[job];
        Resource = JobMechanic.Initial;
        moves = [p.Setup with { Timing = JobMechanic.SetupSlot }, p.FollowUp with { Timing = JobMechanic.FollowSlot },
            p.Control with { Timing = JobMechanic.ControlSlot }, p.Defense with { Timing = Slot.Ogcd }, p.Filler];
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
        Math.Max(0, wildfireUntil - Time));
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

    private bool FollowUpFits()
    {
        var next = Math.Max(Time + profile.SetupDelay, readyAt.GetValueOrDefault(XaiverPvpPracticeKind.FollowUp));
        if (JobMechanic.FollowSlot == Slot.Gcd)
            next = Math.Max(next, JobMechanic.SetupSlot == Slot.Gcd ? Time + GcdBeats : gcdReadyAt);
        var end = Math.Min(Duration, Time + WindowLength);
        return next < end && Enumerable.Range(next, end - next).Any(t => !GuardedAt(t));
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
            if (SetupActive) return new(move, false, "不可覆蓋尚未結束的接技窗口");
            if (Resource < JobMechanic.Cost)
                return new(move, false, $"{JobMechanic.Resource}不足（需要 {JobMechanic.Cost}）");
        }
        if (move.Kind == XaiverPvpPracticeKind.FollowUp)
        {
            if (!SetupActive) return new(move, false, "需要先做本情境的起手");
            if (Time < followUpAt) return new(move, false, $"後續條件尚差 {followUpAt - Time} 回合");
        }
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
            XaiverPvpPracticeKind.FollowUp => TargetGuarded ? "目標防禦中，接技效益較低" : "趁起手窗口仍在，銜接後續",
            XaiverPvpPracticeKind.Setup => TargetGuarded ? "防禦窗口中，通常先留起手" :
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
        var follow = !TargetGuarded ? Pick(XaiverPvpPracticeKind.FollowUp) : null;
        var pressure = TempoWindow && !TargetGuarded ? Pick(XaiverPvpPracticeKind.Control) : null;
        var setup = !TargetGuarded && !SetupActive && FollowUpFits() ? Pick(XaiverPvpPracticeKind.Setup) : null;
        // Keep the GCD free when a follow-up is about to become available; an oGCD may still fit.
        var reserveGcd = SetupActive && JobMechanic.FollowSlot == Slot.Gcd &&
            Enumerable.Range(Time, Math.Min(Duration, setupUntil) - Time).Any(t =>
                t >= followUpAt && t >= gcdReadyAt && t < Time + GcdBeats && !GuardedAt(t));
        if (reserveGcd && pressure?.Move.Timing == Slot.Gcd) pressure = null;
        if (Incoming && Health < profile.SafetyThreshold && defense is not null) return defense;
        if (profile.Priority == Focus.Stabilize && Incoming && Time >= barrierUntil && defense is not null)
            return defense with { Why = "此職的示範優先穩住承壓，保留後續窗口" };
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
            XaiverPvpPracticeKind.Control => TempoWindow ? 4 : 1,
            XaiverPvpPracticeKind.Filler => 2,
            XaiverPvpPracticeKind.BlazingShot => WildfireActive ? 5 : 3,
            _ => 0
        };
        if (TargetGuarded) points /= 2;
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
                case XaiverPvpPracticeKind.FollowUp: setupUntil = 0; break;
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
}
