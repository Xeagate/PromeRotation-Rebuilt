namespace XaiverRotation.Engine;

public enum XaiverPvpExercise { Burst, Pressure, GuardedTarget, Tempo }
public enum XaiverPvpPracticeKind { Setup, FollowUp, Control, Defense, Filler }

/// <summary>Teaching model, not a game timing or damage calculator. Inputs are synthetic only.</summary>
public sealed class XaiverPvpPractice
{
    public const int Duration = 24;
    public sealed record Move(string Name, XaiverPvpPracticeKind Kind, int Reuse);
    public sealed record Option(Move Move, bool Available, string Why);
    public sealed record Beat(int Time, int HealthBefore, bool TargetGuarded, string? Action, string Why, int TargetPoints);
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
        [19] = Job("Imperator", "Blade of Faith", "Shield Smite", "Holy Sheltron", "Fast Blade", Focus.Stabilize, "注意防守與信念之劍的接技窗口。", delay: 1, safety: 76),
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
        [39] = Job("Death Warrant", "Communio", "Grim Swathe", "Arcane Crest", "Slice", Focus.Chain, "先建立斬首令窗口，再安排接技；不是所有回合都適合交爆發。", delay: 2, safety: 71),
        [41] = Job("Uncoiled Fury", "Uncoiled Twinfang", "Sanguine Feast", "Bloodbath", "Steel Fangs", Focus.Chain, "飛蛇後續就緒優先銜接，不拿它填掉防禦回合。", delay: 1, safety: 67, reuse: 6),
        [23] = Job("Apex Arrow", "Blast Arrow", "Silent Nocturne", "The Warden's Paean", "Powerful Shot", Focus.Intercept, "先看有沒有干擾機會，再銜接絕峰箭的後續。", delay: 1, safety: 75),
        [31] = Job("Analysis", "Drill", "Air Anchor", "Guard", "Blast Charge", Focus.Chain, "分析前先確認後續鑽頭來得及接，不在防禦時空耗起手。", delay: 1, safety: 72, reuse: 6),
        [38] = Job("Honing Dance", "Honing Ovation", "Starfall Dance", "Curing Waltz", "Cascade", Focus.Stabilize, "刃舞先累積演練節奏，再選結束技；承壓時可優先保命。", delay: 2, safety: 78),
        [25] = Job("Wreath of Fire", "Flare Star", "Wreath of Ice", "Guard", "Fire", Focus.Chain, "保留火系後續直到情境允許，不把防禦窗口當成爆發點。", delay: 2, safety: 74),
        [27] = Job("Crimson Cyclone", "Crimson Strike", "Slipstream", "Radiant Aegis", "Ruin III", Focus.Intercept, "把接技和施壓窗口分開；沒準備好時用基本法術銜接。", delay: 1, safety: 75),
        [35] = Job("Enchanted Riposte", "Enchanted Zwerchhau", "Vice of Thorns", "Forte", "Jolt III", Focus.Chain, "近戰變招中先接完可用後續，避免重新起手蓋掉窗口。", delay: 1, safety: 73),
        [42] = Job("Subtractive Palette", "Comet in Black", "Comet", "Tempera Coat", "Fire in Red", Focus.Chain, "練習確認減色後的後續狀態，保留自身護盾處理壓力。", delay: 1, safety: 77),
    };

    private readonly Profile profile;
    private readonly Move[] moves;
    private readonly Dictionary<XaiverPvpPracticeKind, int> readyAt = new();
    private int setupUntil;
    private int followUpAt;
    private int barrierUntil;
    private int controlledUntil;

    public XaiverPvpPractice(uint job, XaiverPvpExercise exercise)
    {
        if (!Profiles.TryGetValue(job, out var p)) throw new ArgumentOutOfRangeException(nameof(job));
        if (!Enum.IsDefined(exercise)) throw new ArgumentOutOfRangeException(nameof(exercise));
        profile = p;
        moves = [p.Setup, p.FollowUp, p.Control, p.Defense, p.Filler];
        Exercise = exercise;
        Health = exercise == XaiverPvpExercise.Pressure ? 57 : 100;
    }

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
        var end = Math.Min(Duration, Time + 5);
        return next < end && Enumerable.Range(next, end - next).Any(t => !GuardedAt(t));
    }

    private bool GuardedAt(int time) => Exercise == XaiverPvpExercise.GuardedTarget && (time % 8 is >= 1 and <= 3);

    public IReadOnlyList<Option> Options() => moves.Select(Evaluate).ToArray();

    private Option Evaluate(Move move)
    {
        if (Finished) return new(move, false, "演練已結束");
        var remaining = readyAt.GetValueOrDefault(move.Kind) - Time;
        if (remaining > 0) return new(move, false, $"模擬冷卻剩 {remaining} 回合");
        if (move.Kind == XaiverPvpPracticeKind.FollowUp)
        {
            if (!SetupActive) return new(move, false, "需要先做本情境的起手");
            if (Time < followUpAt) return new(move, false, $"後續條件尚差 {followUpAt - Time} 回合");
        }
        return new(move, true, move.Kind switch
        {
            XaiverPvpPracticeKind.Defense => Incoming ? "有來襲壓力，先保命" : "保命技能可用，非高壓時可留著",
            XaiverPvpPracticeKind.Control => TempoWindow ? "對手露出施壓時機" : "可選擇施壓，沒有額外時機加成",
            XaiverPvpPracticeKind.FollowUp => TargetGuarded ? "目標防禦中，接技效益較低" : "趁起手窗口仍在，銜接後續",
            XaiverPvpPracticeKind.Setup => TargetGuarded ? "防禦窗口中，通常先留起手" :
                SetupActive ? "會覆蓋尚未用完的窗口" :
                !FollowUpFits() ? "後續來不及銜接，建議留起手" : "開啟本情境的接技窗口",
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
        if (Incoming && Health < profile.SafetyThreshold && defense is not null) return defense;
        if (profile.Priority == Focus.Stabilize && Incoming && Time >= barrierUntil && defense is not null)
            return defense with { Why = "此職的示範優先穩住承壓，保留後續窗口" };
        if (profile.Priority == Focus.Intercept && pressure is not null && (!SetupActive || setupUntil - Time >= 2))
            return pressure with { Why = "此職的示範先把握干擾時機，再安排接技" };
        if (profile.Priority == Focus.Chain && setup is not null && pressure is not null)
            return setup with { Why = "此職的示範優先保住完整接技窗口" };
        return follow ?? pressure ?? setup ?? Pick(XaiverPvpPracticeKind.Filler);
    }

    public Beat? StepDemo()
    {
        var choice = Suggest();
        return choice is null ? Wait() : Advance(choice.Move, choice.Why);
    }

    public Beat? Wait() => Finished ? null : Advance(null, TargetGuarded ? "等防禦消失" : "留技能／等冷卻");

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
            _ => 0
        };
        if (TargetGuarded) points /= 2;
        var beat = new Beat(Time, Health, TargetGuarded, move?.Name, why, points);
        TargetScore += points;
        if (move is not null)
        {
            readyAt[move.Kind] = Time + move.Reuse;
            switch (move.Kind)
            {
                case XaiverPvpPracticeKind.Setup:
                    setupUntil = Time + 5;
                    followUpAt = Time + profile.SetupDelay;
                    break;
                case XaiverPvpPracticeKind.FollowUp: setupUntil = 0; break;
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
        return beat;
    }
}
