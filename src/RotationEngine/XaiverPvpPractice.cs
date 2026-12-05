namespace XaiverRotation.Engine;

public enum XaiverPvpExercise { Burst, Pressure, GuardedTarget }
public enum XaiverPvpPracticeKind { Setup, FollowUp, Control, Defense, Filler }

/// <summary>Teaching model, not a game timing or damage calculator. Inputs are synthetic only.</summary>
public sealed class XaiverPvpPractice
{
    public const int Duration = 24;
    public sealed record Move(string Name, XaiverPvpPracticeKind Kind, int Reuse);
    public sealed record Option(Move Move, bool Available, string Why);
    public sealed record Beat(int Time, int HealthBefore, bool TargetGuarded, string? Action, string Why, int TargetPoints);
    private sealed record Profile(Move Setup, Move FollowUp, Move Control, Move Defense, Move Filler);
    private static Profile Job(string setup, string follow, string control, string defense, string filler, int reuse = 8) =>
        new(new(setup, XaiverPvpPracticeKind.Setup, reuse), new(follow, XaiverPvpPracticeKind.FollowUp, 3),
            new(control, XaiverPvpPracticeKind.Control, 7), new(defense, XaiverPvpPracticeKind.Defense, 9),
            new(filler, XaiverPvpPracticeKind.Filler, 2));

    // These are curated teaching pairs and opportunities, not automatic combat priorities.
    // Reuse values and setup windows belong only to the scenario.
    private static readonly IReadOnlyDictionary<uint, Profile> Profiles = new Dictionary<uint, Profile>
    {
        [19] = Job("Imperator", "Blade of Faith", "Shield Smite", "Holy Sheltron", "Fast Blade"),
        [21] = Job("Primal Rend", "Primal Ruination", "Blota", "Bloodwhetting", "Heavy Swing"),
        [32] = Job("Salted Earth", "Salt and Darkness", "Plunge", "The Blackest Night", "Hard Slash"),
        [37] = Job("Gnashing Fang", "Savage Claw", "Rough Divide", "Heart of Corundum", "Keen Edge"),
        [24] = Job("Seraph Strike", "Glare IV", "Miracle of Nature", "Aquaveil", "Glare III"),
        [28] = Job("Biolysis", "Deployment Tactics", "Chain Stratagem", "Adloquium", "Broil IV"),
        [33] = Job("Macrocosmos", "Microcosmos", "Gravity II", "Aspected Benefic", "Fall Malefic"),
        [40] = Job("Eukrasia", "Eukrasian Dosis III", "Phlegma III", "Kardia", "Dosis III"),
        [20] = Job("Leaping Opo", "Rising Raptor", "Demolish", "Guard", "Dragon Kick"),
        [22] = Job("Geirskogul", "Nastrond", "Horrid Roar", "Elusive Jump", "Raiden Thrust"),
        [30] = Job("Three Mudra", "Hyosho Ranryu", "Forked Raiju", "Huton", "Spinning Edge"),
        [34] = Job("Ogi Namikiri", "Kaeshi: Namikiri", "Mineuchi", "Hissatsu: Chiten", "Yukikaze"),
        [39] = Job("Death Warrant", "Communio", "Grim Swathe", "Arcane Crest", "Slice"),
        [41] = Job("Uncoiled Fury", "Uncoiled Twinfang", "Sanguine Feast", "Bloodbath", "Steel Fangs", 6),
        [23] = Job("Apex Arrow", "Blast Arrow", "Silent Nocturne", "The Warden's Paean", "Powerful Shot"),
        [31] = Job("Analysis", "Drill", "Air Anchor", "Guard", "Blast Charge", 6),
        [38] = Job("Honing Dance", "Honing Ovation", "Starfall Dance", "Curing Waltz", "Cascade"),
        [25] = Job("Wreath of Fire", "Flare Star", "Wreath of Ice", "Guard", "Fire"),
        [27] = Job("Crimson Cyclone", "Crimson Strike", "Slipstream", "Radiant Aegis", "Ruin III"),
        [35] = Job("Enchanted Riposte", "Enchanted Zwerchhau", "Vice of Thorns", "Forte", "Jolt III"),
        [42] = Job("Subtractive Palette", "Comet in Black", "Comet", "Tempera Coat", "Fire in Red"),
    };

    private readonly Move[] moves;
    private readonly Dictionary<XaiverPvpPracticeKind, int> readyAt = new();
    private int setupUntil;
    private int barrierUntil;
    private int controlledUntil;

    public XaiverPvpPractice(uint job, XaiverPvpExercise exercise)
    {
        if (!Profiles.TryGetValue(job, out var p)) throw new ArgumentOutOfRangeException(nameof(job));
        if (!Enum.IsDefined(exercise)) throw new ArgumentOutOfRangeException(nameof(exercise));
        moves = [p.Setup, p.FollowUp, p.Control, p.Defense, p.Filler];
        Exercise = exercise;
        Health = exercise == XaiverPvpExercise.Pressure ? 57 : 100;
    }

    public XaiverPvpExercise Exercise { get; }
    public int Time { get; private set; }
    public int Health { get; private set; }
    public int TargetScore { get; private set; }
    public bool Finished => Time >= Duration || Health == 0;
    public bool TargetGuarded => Exercise == XaiverPvpExercise.GuardedTarget && (Time % 8 is >= 1 and <= 3);
    public bool Incoming => Exercise == XaiverPvpExercise.Pressure && Time % 5 is 0 or 1;
    public bool SetupActive => Time < setupUntil;
    private bool InterruptOpportunity => Time % 7 == 4;

    public IReadOnlyList<Option> Options() => moves.Select(Evaluate).ToArray();

    private Option Evaluate(Move move)
    {
        if (Finished) return new(move, false, "演練已結束");
        var remaining = readyAt.GetValueOrDefault(move.Kind) - Time;
        if (remaining > 0) return new(move, false, $"模擬冷卻剩 {remaining} 回合");
        if (move.Kind == XaiverPvpPracticeKind.FollowUp && !SetupActive)
            return new(move, false, "需要先做本情境的起手");
        return new(move, true, move.Kind switch
        {
            XaiverPvpPracticeKind.Defense => Incoming ? "有來襲壓力，先保命" : "保命技能可用，非高壓時可留著",
            XaiverPvpPracticeKind.Control => InterruptOpportunity ? "對手露出施壓時機" : "可選擇施壓，沒有額外時機加成",
            XaiverPvpPracticeKind.FollowUp => TargetGuarded ? "目標防禦中，接技效益較低" : "趁起手窗口仍在，銜接後續",
            XaiverPvpPracticeKind.Setup => TargetGuarded ? "目標防禦中，通常先留起手" : "開啟本情境的接技窗口",
            _ => TargetGuarded ? "只用填充，保留重要技能" : "用基本技能銜接"
        });
    }

    public Option? Suggest()
    {
        var available = Options().Where(o => o.Available).ToArray();
        Option? Pick(XaiverPvpPracticeKind kind) => available.FirstOrDefault(o => o.Move.Kind == kind);
        return (Incoming && Health < 73 ? Pick(XaiverPvpPracticeKind.Defense) : null)
            ?? (!TargetGuarded ? Pick(XaiverPvpPracticeKind.FollowUp) : null)
            ?? (InterruptOpportunity && !TargetGuarded ? Pick(XaiverPvpPracticeKind.Control) : null)
            ?? (!TargetGuarded ? Pick(XaiverPvpPracticeKind.Setup) : null)
            ?? Pick(XaiverPvpPracticeKind.Filler);
    }

    public Beat? StepDemo()
    {
        var choice = Suggest();
        return choice is null ? Wait() : Play(choice.Move.Kind);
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
            XaiverPvpPracticeKind.Control => InterruptOpportunity ? 4 : 1,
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
                case XaiverPvpPracticeKind.Setup: setupUntil = Time + 5; break;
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
