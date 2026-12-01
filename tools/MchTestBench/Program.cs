using PromeRotation.Rebuilt.Engine;

static string Ask(string label, string fallback)
{
    Console.Write($"{label} [{fallback}]: ");
    var value = Console.ReadLine();
    return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
}

static bool AskBool(string label, bool fallback)
{
    while (true)
    {
        var value = Ask(label + " (y/n)", fallback ? "y" : "n").ToLowerInvariant();
        if (value is "y" or "yes") return true;
        if (value is "n" or "no") return false;
        Console.WriteLine("請輸入 y 或 n。");
    }
}

static int AskInt(string label, int fallback, int min, int max)
{
    while (true)
    {
        if (int.TryParse(Ask(label, fallback.ToString()), out var value) && value >= min && value <= max)
            return value;
        Console.WriteLine($"請輸入 {min} 到 {max} 之間的整數。");
    }
}

static double AskGauge(string label, double fallback)
{
    while (true)
    {
        if (double.TryParse(Ask(label, fallback.ToString("0.##")), out var value) &&
            double.IsFinite(value) && value is >= 0 and <= 100)
            return value;
        Console.WriteLine("Gauge 必須是 0 到 100 的數字。");
    }
}

Console.WriteLine("========================================");
Console.WriteLine(" Xaiver MCH Test Bench (離線語意測試台)");
Console.WriteLine("========================================");
Console.WriteLine("此工具只測試 Xaiver 的決策意圖，不連線遊戲、不讀取記憶體、不送出技能。");
Console.WriteLine();

var planner = new XaiverMachinistPlanner();
while (true)
{
    Console.WriteLine("測試模式：");
    Console.WriteLine("  1. 單體一般循環");
    Console.WriteLine("  2. 3+ 目標 AoE");
    Console.WriteLine("  3. Overheat 持續階段");
    Console.WriteLine("  4. 自訂戰鬥狀態（完整技能就緒旗標）");
    Console.WriteLine("  0. 離開");
    var mode = AskInt("選擇", 1, 0, 4);
    if (mode == 0) break;

    var targetCount = mode switch
    {
        2 => 3,
        3 => 1,
        _ => mode == 1 ? 1 : AskInt("目標數", 1, 1, 20)
    };
    var heat = mode == 4 ? AskGauge("Heat", 50) : mode == 3 ? 50 : 70;
    var battery = mode == 4 ? AskGauge("Battery", 50) : 60;
    var overheat = mode == 3 || (mode == 4 && AskBool("Overheat 已啟動", false));
    var gcdReady = mode != 4 || AskBool("GCD 已就緒", true);
    var wildfireReady = mode != 4 || AskBool("Wildfire 已就緒", true);
    var burstActive = mode != 4 || AskBool("目前位於有效爆發窗口", true);
    var slots = mode == 4 ? AskInt("可用 oGCD weave slots", 1, 0, 2) : 1;
    var hyperchargeReady = mode != 4 || AskBool("Hypercharge 已就緒", true);
    var queenReady = mode != 4 || AskBool("Automaton Queen 已就緒", true);
    var reassembleReady = mode != 4 || AskBool("Reassemble 已就緒", true);
    var drillReady = mode != 4 || AskBool("Drill 已就緒", true);
    var airAnchorReady = mode != 4 || AskBool("Air Anchor 已就緒", true);
    var chainsawReady = mode != 4 || AskBool("Chain Saw 已就緒", true);
    var excavatorReady = mode != 4 || AskBool("Excavator 已就緒", targetCount >= 3);
    var fullMetalReady = mode == 4 && AskBool("Full Metal Field 已就緒", false);
    var comboAvailable = mode != 4 || AskBool("Combo 可繼續", true);
    var areaFillerReady = mode == 2 || (mode == 4 && AskBool("Spread Shot / Scattergun 已就緒", targetCount >= 3));
    var singleChargeReady = mode != 4 || AskBool("單體充能技能已就緒", true);
    var areaChargeReady = mode != 4 || AskBool("範圍充能技能已就緒", true);
    var barrelReady = mode != 4 || AskBool("Barrel Stabilizer 已就緒", true);
    var singleChargeAtCap = mode != 4 || AskBool("單體充能已滿", false);
    var areaChargeAtCap = mode != 4 || AskBool("範圍充能已滿", false);
    var hyperchargedActive = mode == 3 || (mode == 4 && AskBool("Hypercharged 狀態有效", overheat));

    var state = new XaiverMachinistState(
        InCombat: true,
        HasTarget: true,
        TargetCount: targetCount,
        GcdReady: gcdReady,
        Heat: heat,
        Battery: battery,
        OverheatActive: overheat,
        SingleTargetOverheatActionReady: overheat,
        AreaOverheatActionReady: overheat,
        WildfireReady: wildfireReady,
        BurstWindowActive: burstActive,
        HyperchargeReady: hyperchargeReady && !overheat,
        AutomatonQueenReady: queenReady,
        ReassembleReady: reassembleReady,
        DrillReady: drillReady,
        AirAnchorReady: airAnchorReady,
        ChainsawReady: chainsawReady,
        ExcavatorReady: excavatorReady,
        FullMetalFieldReady: fullMetalReady,
        ComboAvailable: comboAvailable,
        SingleTargetChargeActionReady: singleChargeReady,
        AreaChargeActionReady: areaChargeReady,
        BarrelStabilizerReady: barrelReady,
        SingleTargetChargeAtCap: singleChargeAtCap,
        AreaChargeAtCap: areaChargeAtCap,
        HyperchargedStatusActive: hyperchargedActive,
        AvailableOgcdSlots: slots)
    {
        AreaFillerReady = areaFillerReady
    };

    var plan = planner.Evaluate(state);
    Console.WriteLine();
    Console.WriteLine($"模式：{(plan.UseAoEMode ? "AoE" : "單體")}");
    Console.WriteLine($"GCD 意圖：{plan.GcdIntent}");
    Console.WriteLine($"  原因：{plan.GcdReason}");
    if (plan.PreparedToolIntent != XaiverMachinistIntent.None)
        Console.WriteLine($"  Reassemble 目標：{plan.PreparedToolIntent}");
    Console.WriteLine($"oGCD #1：{plan.OgcdIntent}");
    Console.WriteLine($"  原因：{plan.OgcdReason}");
    Console.WriteLine($"oGCD #2：{plan.AdditionalOgcdIntent}");
    Console.WriteLine($"  原因：{plan.AdditionalOgcdReason}");
    Console.WriteLine();
    Console.WriteLine("注意：預設模式使用合成測試資料；自訂模式可逐項控制技能就緒狀態。");
    Console.WriteLine("此結果是語意規則測試，不代表遊戲內實際可用技能或最佳化輸出。");
    Console.WriteLine("----------------------------------------");
}
Console.WriteLine("Xaiver MCH Test Bench 已結束。");
