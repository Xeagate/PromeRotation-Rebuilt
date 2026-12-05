using XaiverRotation.Engine;

var sample = new XaiverMachinistState(
    InCombat: true, HasTarget: true, TargetCount: 1, GcdReady: true,
    Heat: 0, Battery: 0, OverheatActive: false,
    SingleTargetOverheatActionReady: false, AreaOverheatActionReady: false,
    WildfireReady: false, BurstWindowActive: false, HyperchargeReady: false,
    AutomatonQueenReady: false, ReassembleReady: false, DrillReady: false,
    AirAnchorReady: false, ChainsawReady: false, ExcavatorReady: false,
    FullMetalFieldReady: false, ComboAvailable: true, SingleTargetChargeActionReady: false,
    AreaChargeActionReady: false, BarrelStabilizerReady: false, AvailableOgcdSlots: 0);

IOfflineRotation rotation = new MachinistRotationExample();
var decision = rotation.Decide(sample);
Console.WriteLine($"{rotation.Job}: GCD={decision.Gcd}, oGCD={decision.FirstOffGcd}, 第二插技={decision.SecondOffGcd}");
Require(decision.Gcd == XaiverMachinistIntent.ContinueCombo &&
        decision.FirstOffGcd == XaiverMachinistIntent.None &&
        decision.SecondOffGcd == XaiverMachinistIntent.None, "有連段，無插技時只回傳 GCD");

var noTarget = rotation.Decide(sample with { HasTarget = false, TargetCount = 0 });
Require(noTarget.Gcd == XaiverMachinistIntent.None && noTarget.FirstOffGcd == XaiverMachinistIntent.None,
    "沒有目標，不應產生攻擊候選");

// Fake actor, zone and clock. This timeline knows nothing about the game.
const ulong demoActor = 10;
const uint demoTerritory = 50;
var battle = new XaiverCombatTimeline();
Require(!battle.TryClaimOpener(demoActor, demoTerritory, 9900), "未觀測到進戰，不可起手");
battle.ObserveCombat(demoActor, demoTerritory, inCombat: true, now: 10000);
Require(!battle.TryClaimOpener(demoActor, demoTerritory, 15001), "超過五秒，回一般循環");

var step = XaiverMachinistLivePolicy.BeginOpener(level: 100, area: false, wildfireRecast: 0, heat: 0, battery: 0);
Require(step == XaiverMachinistOpener.AirAnchor, "符合條件的單體起手由空氣錨開始");
Require(battle.TryClaimOpener(demoActor, demoTerritory, 10100), "首次進戰後可領取起手");
Require(!battle.TryClaimOpener(demoActor, demoTerritory, 10200), "同一場不能重複起手");

var toolOrder = new List<XaiverMachinistOpener>();
while (step != XaiverMachinistOpener.Done)
{
    toolOrder.Add(step);
    // Simulation only. The live executor advances only after native acceptance.
    step = XaiverMachinistLivePolicy.AdvanceOpener(step, actionAccepted: true);
}
Require(toolOrder.SequenceEqual(XaiverInCombatOpener.MachinistSequence), "工具序列必須和內建定義一致");
Console.WriteLine($"起手：{string.Join(" → ", toolOrder.Select(XaiverInCombatOpener.Label))}");

Require(XaiverMachinistLivePolicy.AdvanceOpener(XaiverMachinistOpener.Drill, actionAccepted: false)
    == XaiverMachinistOpener.Done, "鑽頭不可用，不可假裝完成後接下一步");
Require(XaiverMachinistLivePolicy.BeginOpener(100, false, 0, 0, 20, airAnchorRecast: 39)
    == XaiverMachinistOpener.Drill, "已確認先打空氣錨的特殊情境由鑽頭開始");

battle.ObserveCombat(demoActor, demoTerritory, inCombat: false, now: 16000);
battle.ObserveCombat(demoActor, demoTerritory, inCombat: true, now: 17000);
Require(battle.TryClaimOpener(demoActor, demoTerritory, 17500), "下一場才可重新領取起手");
Console.WriteLine("PASS：決策、起手時限、每場一次及回退規則。");

static void Require(bool ok, string description)
{
    if (!ok) throw new InvalidOperationException(description);
}

// Teaching adapter in this example only. Xaiver does not discover or register it.
interface IOfflineRotation
{
    string Job { get; }
    XaiverSemanticRotationEvaluation Decide(XaiverMachinistState state);
}

sealed class MachinistRotationExample : IOfflineRotation
{
    private readonly IXaiverSemanticRotation rotation = new XaiverMachinistSemanticRotation();

    public string Job => rotation.Job;
    public XaiverSemanticRotationEvaluation Decide(XaiverMachinistState state) => rotation.Evaluate(state);
}
