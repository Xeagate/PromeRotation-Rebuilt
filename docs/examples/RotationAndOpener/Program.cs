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
Require(!battle.TryClaimOpener(demoActor, demoTerritory, 9900), "未觀測到進入戰鬥，不可起手");
battle.ObserveCombat(demoActor, demoTerritory, inCombat: true, now: 10000);
Require(!battle.TryClaimOpener(demoActor, demoTerritory, 15001), "超過五秒，回一般循環");

var step = XaiverMachinistLivePolicy.BeginOpener(level: 100, area: false, wildfireRecast: 0, heat: 0, battery: 0);
Require(step == XaiverMachinistOpener.AirAnchor, "符合條件的單體起手由空氣錨開始");
Require(battle.TryClaimOpener(demoActor, demoTerritory, 10100), "首次進入戰鬥後可領取起手");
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

foreach (var fixture in new[] { "xaiver-mch-opener-cues.json", "xaiver-blm-opener-cues.json" })
{
    var timeline = XaiverTimelinePlan.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, fixture)));
    Require(timeline.Evaluate(-1, []).Count == 0, $"{fixture}：不能在倒數播放");
    Require(timeline.Evaluate(799, []).Count == 1, $"{fixture}：第一條 oGCD 暫不顯示");
    Require(timeline.Evaluate(800, []).Count == 2, $"{fixture}：0.8 秒顯示插技提示");
    var cues = timeline.Evaluate(2500, []);
    Require(cues.Count == 3 && cues.All(c => c.ActionId == 0 && !c.SongDurations.HasValue),
        $"{fixture}：所有節點只顯示文字");
}

var independent = XaiverTimelinePlan.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
    "xaiver-mch-timeline-independent-opener.json")));
Require(independent.Matches(job: 31, territory: 0) && !independent.Matches(job: 25, territory: 0),
    "獨立起手只適用機工士");
Require(independent.Evaluate(-1, []).Count == 0, "獨立起手不在倒數播放");
var opening = independent.Evaluate(9999, []);
Require(opening.Select(c => c.At).SequenceEqual(new long[] { 0, 800, 2500, 5000, 7500 }) &&
        opening.All(c => c.Label.StartsWith("【起手｜", StringComparison.Ordinal)) &&
        opening.Where(c => !c.Label.Contains("oGCD", StringComparison.Ordinal)).Select((c, i) =>
            c.Label.StartsWith($"【起手｜第 {i + 1} 個 GCD】", StringComparison.Ordinal)).SequenceEqual(new[] { true, true, true, true }), "正確排列起手 GCD 和 oGCD");
var handoff = independent.Evaluate(10000, []);
Require(handoff.Count == 6 && handoff[^1].At == 10000 &&
        handoff[^1].Label.StartsWith("【循環】", StringComparison.Ordinal) &&
        handoff.All(c => c.ActionId == 0 && !c.SongDurations.HasValue) &&
        independent.Evaluate(12000, []).SequenceEqual(handoff),
    "同一進入戰鬥錨點接循環，沒有施法、設定覆寫或循環重播");
Console.WriteLine("PASS：獨立起手、職業限制和同一時間軸銜接。");

var fifteenGcd = XaiverTimelinePlan.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
    "xaiver-mch-level100-opener-15-gcd.json")));
var gcdStarts = new long[] { 0, 2500, 5000, 7500, 10000, 12500, 14000, 15500, 17000,
    18500, 20000, 22500, 25000, 27500, 30000, 32500 };
var openerCues = fifteenGcd.Evaluate(32500, []);
Require(fifteenGcd.Matches(job: 31, territory: 0) && !fifteenGcd.Matches(job: 25, territory: 0) &&
        fifteenGcd.Evaluate(-1, []).Count == 0,
    "15 格機工士範例不在倒數播放或套用至其他職業");
Require(openerCues.Count == 30 && openerCues.All(c => c.ActionId == 0 && !c.SongDurations.HasValue),
    "15 格機工士範例只提供提示");
for (int i = 0; i < 15; i++)
{
    var slot = openerCues.Where(c => c.At >= gcdStarts[i] && c.At < gcdStarts[i + 1]).ToArray();
    Require(slot.Length >= 1 && slot[0].At == gcdStarts[i] &&
            slot[0].Label.StartsWith($"第 {i + 1} 個 GCD：", StringComparison.Ordinal) &&
            slot.Skip(1).All(c => c.At > slot[0].At &&
                c.Label.StartsWith($"GCD {i + 1}｜", StringComparison.Ordinal)),
        $"第 {i + 1} 格的 GCD 與插技須同格");
    Require(slot.Length - 1 <= (i is >= 5 and <= 9 ? 1 : 2),
        $"第 {i + 1} 格不得超出插技數");
}
Require(openerCues.Single(c => c.Label.Contains("野火", StringComparison.Ordinal)).At == 9150 &&
        openerCues.Single(c => c.At == 20000).Label.Contains("鑽頭", StringComparison.Ordinal),
    "野火先於全金屬爆發，第 2 發鑽頭接在第 5 發烈焰彈後");
Console.WriteLine("PASS：機工士第 1～15 個 GCD 與超荷單插。");

var sectioned = XaiverTimelinePlan.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
    "xaiver-mch-level100-sectioned-opener.json")));
var sectionedOpening = sectioned.Evaluate(32499, []);
Require(sectioned.Matches(31, 0) && !sectioned.Matches(25, 0) &&
        sectioned.Countdown.Select(n => n.RemainingMs).SequenceEqual(new long[] { 4000, 2000 }) &&
        sectioned.Evaluate(-1, []).Count == 0 && sectioned.Evaluate(0, []).Count == 1,
    "倒數只保留手動清單，不進播放事件");
Require(sectionedOpening.SequenceEqual(openerCues) &&
        sectioned.Preview.Take(openerCues.Count).Select(c => c.At).SequenceEqual(openerCues.Select(c => c.At)) &&
        sectioned.Evaluate(32500, []).Count == 31 &&
        sectioned.Evaluate(32500, [])[30].At == 32500,
    "分段版與 15 格平面版相同，預覽同秒，並可接續同一時間零點");

RejectSectioned("""{"schemaVersion":1,"durationSeconds":5,"opener":[{"gcd":"烈焰彈","gcdSeconds":1.5,"weaves":[{"name":"A","offsetSeconds":0.5},{"name":"B","offsetSeconds":1}]}]}""");
RejectSectioned("""{"schemaVersion":1,"durationSeconds":5,"opener":[{"gcd":"空氣錨","gcdSeconds":2.5,"weaves":[{"name":"A","offsetSeconds":2.5}]}]}""");
RejectSectioned("""{"schemaVersion":1,"durationSeconds":5,"opener":[{"gcd":"空氣錨","gcdSeconds":2.5,"weaves":[{"name":"A","offsetSeconds":1.4},{"name":"B","offsetSeconds":0.7}]}]}""");
RejectSectioned("""{"schemaVersion":1,"durationSeconds":2,"opener":[{"gcd":"空氣錨","gcdSeconds":2.5}]}""");
RejectSectioned("""{"schemaVersion":1,"durationSeconds":5,"countdown":[{"name":"藥水","secondsRemaining":-2}],"opener":[{"gcd":"空氣錨","gcdSeconds":2.5}]}""");
RejectSectioned("""{"schemaVersion":1,"durationSeconds":5,"opener":[]}""");
Console.WriteLine("PASS：分段起手與平面版一致，手動倒數與播放隔離，無效插技拒絕匯入。");

var autoPlan = XaiverTimelinePlan.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
    "xaiver-mch-level100-auto-opener.json")));
Require(!sectioned.ExecutesOpener && autoPlan.ExecutesOpener && autoPlan.OpenerActions.Count == 32 &&
        autoPlan.OpenerActions[0] is { At: -4000, Row: 2876, Self: true } &&
        autoPlan.OpenerActions[1] is { At: -2000, Row: 49235, HighQuality: true, Kind: XaiverOpenerActionKind.Item } &&
        autoPlan.Evaluate(0, []).Single().ActionId == 0,
    "舊檔維持提示；繁中自動檔用 ID，倒數與提示不進同一條播放路徑");

var queue = new XaiverOpenerSequence();
queue.Arm(autoPlan.OpenerActions);
Require(queue.Next(700, false, 0, null) is null &&
        queue.Next(1000, false, 0, 3999)?.Row == 2876, "只在已觀測原生倒數後送出整備");
queue.Accepted();
Require(queue.Next(1050, false, 0, 3950) is null &&
        queue.Next(3000, false, 0, 1999)?.Row == 49235, "同一步不重複，接著用指定爆發藥");
queue.Accepted();
Require(queue.Next(3100, false, 0, null) is null && !queue.IsActive,
    "倒數取消後不能等待下一次倒數或進入戰鬥補打");
queue.Arm(autoPlan.OpenerActions);
Require(queue.Next(5000, true, 0, null)?.Row == 16500, "已進入戰鬥只候選主技能，不補倒數動作");
queue.Accepted();
Require(queue.Next(5700, true, 700, null)?.Row == 7414, "已接受 GCD 才能執行同格插技");
queue.Accepted();
Require(queue.Next(5800, false, 0, null) is null && !queue.IsActive, "退戰停止且不重播");
queue.Arm(autoPlan.OpenerActions);
Require(queue.Next(8000, true, 1400, null) is null &&
        queue.Next(9100, true, 2500, null)?.Row == 16498, "第一格主技能過期時跳過該格所有插技");
queue.Stop();
Require(queue.Next(9200, true, 2600, null) is null, "取消、團滅及重設不能送出舊動作");

RejectSectioned("""{"schemaVersion":1,"durationSeconds":5,"executeOpener":true,"opener":[{"gcd":"空氣錨","actionId":16500,"gcdSeconds":2.5}]}""");
RejectSectioned("""{"schemaVersion":1,"durationSeconds":5,"Meta":{"JobId":31},"executeOpener":true,"opener":[{"gcd":"空氣錨","gcdSeconds":2.5}]}""");
RejectSectioned("""{"schemaVersion":1,"durationSeconds":5,"Meta":{"JobId":31},"executeOpener":true,"countdown":[{"name":"整備","secondsRemaining":3,"actionId":2876,"itemId":44161}],"opener":[{"gcd":"空氣錨","actionId":16500,"gcdSeconds":2.5}]}""");
RejectSectioned("""{"schemaVersion":1,"durationSeconds":5,"Meta":{"TerritoryId":true},"events":[{"name":"提示","startSeconds":1,"durationSeconds":1}]}""");
RejectSectioned("""{"schemaVersion":1,"durationSeconds":5,"executeOpener":"true","events":[{"name":"提示","startSeconds":1,"durationSeconds":1}]}""");
RejectSectioned("""{"schemaVersion":1,"durationSeconds":5,"Meta":{"JobId":31},"executeOpener":true,"countdown":[{"name":"整備","secondsRemaining":0.049,"actionId":2876}],"opener":[{"gcd":"空氣錨","actionId":16500,"gcdSeconds":2.5}]}""");
RejectSectioned("""{"schemaVersion":1,"durationSeconds":5,"Meta":{"JobId":31},"executeOpener":true,"countdown":[{"name":"整備","secondsRemaining":0.050,"actionId":2876}],"opener":[{"gcd":"空氣錨","actionId":16500,"gcdSeconds":2.5}]}""");
Console.WriteLine("PASS：自動起手以 ID 調度，驗證倒數、用藥、逾時、取消與退戰。");

var wipeOwner = new XaiverTimelineContext(197, 31, 1000);
var wipeRetry = new XaiverWipeOpenerRetry();
XaiverOpenerRetryGrant? ObserveRetry(long tick, bool alive = true, bool inCombat = false,
    bool transitioning = false, bool countdown = false, XaiverTimelinePlan? loaded = null,
    XaiverTimelineContext? observed = null, bool allowed = true)
    => wipeRetry.Consume(loaded ?? autoPlan, observed ?? wipeOwner, tick, allowed, alive, inCombat, transitioning, countdown);
Require(ObserveRetry(1500, alive: false) is null && ObserveRetry(2000) is null,
    "未收到團滅事件的死亡與復活不能重新預備起手");
wipeRetry.Queue(new(sectioned, wipeOwner, false, false), 1000);
Require(!wipeRetry.IsPending, "提示軸不能取得自動起手權限");
wipeRetry.Queue(new(autoPlan, wipeOwner, true, true), 1000);
wipeRetry.Queue(new(autoPlan, wipeOwner, false, false), 1500);
Require(ObserveRetry(1500) is null && ObserveRetry(2000, alive: false) is null &&
        ObserveRetry(2100, inCombat: true) is null && ObserveRetry(2200, transitioning: true) is null &&
        ObserveRetry(2300, countdown: true) is null && ObserveRetry(2400, observed: default(XaiverTimelineContext)) is null &&
        wipeRetry.IsPending, "等待重置與復活，不沿用舊倒數");
Require(ObserveRetry(2500) is { AutomaticTargeting: true, AreaMode: true } restored &&
        ReferenceEquals(restored.Plan, autoPlan) && ObserveRetry(3500) is null,
    "同情境只重新預備一次，保留原選敵及群怪模式且不被重複團滅通知改寫");
wipeRetry.Queue(new(autoPlan, wipeOwner, false, false), 4000);
Require(ObserveRetry(5200, observed: wipeOwner with { Territory = 1001 }) is null && !wipeRetry.IsPending,
    "換區後取消重新預備");
wipeRetry.Queue(new(autoPlan, wipeOwner, false, false), 6000);
Require(ObserveRetry(7200, loaded: sectioned) is null && !wipeRetry.IsPending,
    "更換檔案不重用舊授權");
wipeRetry.Queue(new(autoPlan, wipeOwner, false, false), 8000);
Require(ObserveRetry(9200, allowed: false) is null && !wipeRetry.IsPending,
    "關閉控制或進入練習模式不重新預備");
wipeRetry.Queue(new(autoPlan, wipeOwner, false, false), 10000);
Require(ObserveRetry(55000) is null && !wipeRetry.IsPending, "等待過久不保留授權");
wipeRetry.Queue(new(autoPlan, wipeOwner, false, false), 56000);
wipeRetry.Cancel();
Require(ObserveRetry(58000) is null, "手動停止後不重新預備");
Console.WriteLine("PASS：團滅後只重新預備同一個已啟用的自動起手；單人死亡不重播。");

var retained = new XaiverTimelinePlayback();
retained.Load(autoPlan);
Require(ReferenceEquals(retained.Plan, autoPlan) && !retained.IsArmed, "載入不是預備");
Require(retained.Arm(wipeOwner, false), "已載入規劃可預備");
retained.Observe(wipeOwner, true, 1000);
retained.Process();
Require(retained.InProgress && retained.Recent.Count > 0, "進入戰鬥後有暫存提示");
retained.Observe(wipeOwner, false, 2000);
Require(!retained.IsArmed && ReferenceEquals(retained.Plan, autoPlan), "正常退戰不卸載");
Require(retained.Arm(wipeOwner, false), "免重匯即可再次預備");
retained.Stop("團滅");
Require(!retained.IsArmed && ReferenceEquals(retained.Plan, autoPlan), "團滅不卸載");
Require(retained.Arm(wipeOwner, false), "團滅後仍保留可預備的檔案");
retained.Observe(default, false, 3000);
Require(!retained.IsArmed && ReferenceEquals(retained.Plan, autoPlan), "死亡或角色資料暫時不可用不卸載");
Require(retained.Arm(wipeOwner, false), "仍可預備");
retained.Observe(wipeOwner with { Territory = 1001 }, false, 3500);
Require(!retained.IsArmed && ReferenceEquals(retained.Plan, autoPlan), "換區不卸載");
retained.Unload();
Require(retained.Plan is null && !retained.IsArmed && retained.Recent.Count == 0,
    "手動卸載後沒有規劃或殘留動作");
retained.Load(autoPlan);
Require(retained.Arm(wipeOwner, false), "重啟前的執行狀態可被清除");
retained.Observe(wipeOwner, true, 4000);
retained.Process();
retained.ResetForNewSession();
Require(retained.Plan is null && !retained.IsArmed && !retained.InProgress && retained.Elapsed == 0 &&
        retained.Recent.Count == 0 && retained.SongOverride is null,
    "重開遊戲後重新開始，不載入先前規劃或還原執行狀態");
Console.WriteLine("PASS：同一遊戲時段保留已載入時間軸，手動卸載及新時段確實清空。");

var exampleGcd = autoPlan.OpenerActions.First(a => a.At == 0);
var hostileWeaponskill = new XaiverOpenerActionFacts(true, false, true, 3, false, false, true);
Require(XaiverOpenerValidation.CheckAction(exampleGcd, hostileWeaponskill) == XaiverOpenerIssue.None,
    "正常主技能通過靜態檢查");
Require(XaiverOpenerValidation.CheckAction(exampleGcd, default) == XaiverOpenerIssue.UnknownSkill &&
        XaiverOpenerValidation.CheckAction(exampleGcd, hostileWeaponskill with { PvP = true }) == XaiverOpenerIssue.PvpSkill &&
        XaiverOpenerValidation.CheckAction(exampleGcd, hostileWeaponskill with { MatchesJob = false }) == XaiverOpenerIssue.WrongJob &&
        XaiverOpenerValidation.CheckAction(exampleGcd, hostileWeaponskill with { Category = 4 }) == XaiverOpenerIssue.WrongKind &&
        XaiverOpenerValidation.CheckAction(exampleGcd with { Kind = XaiverOpenerActionKind.Ability }, hostileWeaponskill) == XaiverOpenerIssue.WrongKind &&
        XaiverOpenerValidation.CheckAction(exampleGcd, hostileWeaponskill with { Ground = true }) == XaiverOpenerIssue.GroundTarget &&
        XaiverOpenerValidation.CheckAction(exampleGcd with { Self = true }, hostileWeaponskill) == XaiverOpenerIssue.WrongTarget,
    "診斷須分開技能 ID、PvP、職業、類型、地面和自身目標錯誤");
Require(XaiverOpenerValidation.CheckItem(false, false) == XaiverOpenerIssue.UnknownItem &&
        XaiverOpenerValidation.CheckItem(true, false) == XaiverOpenerIssue.NotBurstMedicine &&
        XaiverOpenerValidation.CheckItem(true, true) == XaiverOpenerIssue.None &&
        XaiverOpenerValidation.BlocksArming(XaiverOpenerIssue.WrongKind) &&
        !XaiverOpenerValidation.BlocksArming(XaiverOpenerIssue.SkillDisabled) &&
        !XaiverOpenerValidation.BlocksArming(XaiverOpenerIssue.ItemMissing),
    "設定錯誤阻擋預備；庫存不足與停用技能保留警告、允許略過");
Console.WriteLine("PASS：起手預備與執行共用技能形態、職業、目標與爆發藥檢查。");

var dispatchGroups = new Dictionary<string, int> { ["Tank"] = 4, ["Healer"] = 4, ["Melee"] = 6,
    ["Physical ranged"] = 3, ["Caster"] = 4 };
Require(XaiverRoleLab.Jobs.Count == 21 && XaiverRoleLab.Jobs.Select(job => job.Row).Distinct().Count() == 21 &&
        XaiverRoleLab.Jobs.All(job => job.Capability == XaiverJobCapability.ManualStart) &&
        XaiverRoleLab.Jobs.GroupBy(job => job.Role).All(g => dispatchGroups.GetValueOrDefault(g.Key) == g.Count()),
    "21 職能清單與五類分派不重疊；專用遠距路徑另由控制器接線");
Require(XaiverOpenerValidation.RequiredActionParent(31, 36981) == 25788 &&
        XaiverOpenerValidation.RequiredActionParent(31, 36982) == 7414 &&
        XaiverOpenerValidation.RequiredActionParent(30, 36981) == 0 &&
        !XaiverOpenerValidation.MatchesObservedForm(25788, 25788, 25788, true, false, false) &&
        !XaiverOpenerValidation.MatchesObservedForm(36981, 25788, 36981, false, false, false) &&
        XaiverOpenerValidation.MatchesObservedForm(36981, 25788, 36981, true, false, false) &&
        !XaiverOpenerValidation.MatchesObservedForm(36982, 7414, 36982, false, true, true) &&
        XaiverOpenerValidation.MatchesObservedForm(36982, 7414, 36982, false, true, false),
    "原按鈕、原生變招與 Buff 同時對上才送出；整備不誤用在全金屬爆發");

var cadence = new XaiverOpenerSequence();
cadence.Arm([
    new(0, 1250, 36978, "烈焰彈", XaiverOpenerActionKind.Gcd, false, Slot: 1),
    new(650, 1500, 36979, "第一插", XaiverOpenerActionKind.Ability, false, Slot: 1),
    new(765, 1500, 36980, "第二插", XaiverOpenerActionKind.Ability, false, Slot: 1),
]);
Require(cadence.Next(1000, true, 0, null)?.Row == 36978, "起手先出主技能");
cadence.Accepted();
Require(cadence.Next(1650, true, 650, null)?.Row == 36979 &&
        cadence.Next(1674, true, 674, null) is null &&
        cadence.Next(1675, true, 675, null)?.Row == 36979, "動畫鎖未清可以在短窗內快速重新確認");
cadence.BackoffNativeReject(1675);
Require(cadence.Next(1774, true, 774, null) is null &&
        cadence.Next(1775, true, 775, null)?.Row == 36979, "原生拒絕保留 100ms 重試間隔");
cadence.Accepted();
Require(cadence.ConfirmedWeaves == 1 &&
        !XaiverMachinistLivePolicy.CanWeaveOverheatDamage(cadence.ConfirmedWeaves, .82f, 0),
    "若實際公冷較短，已確認的第一插會限制第二插");

var openerRecovery = new XaiverEncounterRecovery();
Require(openerRecovery.Observe(true, true, false, false, 1000) == XaiverRecoveryDecision.Continue &&
        openerRecovery.Observe(false, false, true, false, 2000) == XaiverRecoveryDecision.Suspend &&
        openerRecovery.Observe(true, true, true, false, 3000) == XaiverRecoveryDecision.ResumeCurrentFight &&
        openerRecovery.Observe(false, false, false, true, 4000) == XaiverRecoveryDecision.RequireRearm,
    "時間軸中途死亡以原敵人與隊友作為同場證據；團滅不能冒充單人復活");
Console.WriteLine("PASS：21 職清單、變招形態、短公冷送出間隔與起手復活邊界。");

static void RejectSectioned(string json)
{
    try { _ = XaiverTimelinePlan.Parse(json); }
    catch (FormatException) { return; }
    throw new InvalidOperationException("無效分段起手不應匯入：" + json);
}

Require(XaiverWeaveBudget.CanWeave(used: 0, gcdRemaining: 1.45f, shortGcd: false, animationLock: 0f) &&
        !XaiverWeaveBudget.CanWeave(used: 0, gcdRemaining: .70f, shortGcd: false, animationLock: 0f) &&
        !XaiverWeaveBudget.CanWeave(used: 1, gcdRemaining: 1.45f, shortGcd: true, animationLock: 0f),
    "合法插技、不擠壓 GCD、短週期不雙插");
Console.WriteLine("PASS：兩份職業時間軸、0.8 秒提示及插技邊界。");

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
