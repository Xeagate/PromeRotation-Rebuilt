using System;
using System.Collections.Generic;
using System.Text.Unicode;

namespace Xaiver.Dalamud;

internal static class UiZhTw
{
    private static readonly Dictionary<string, string> Labels = new(StringComparer.Ordinal)
    {
        ["None"] = "無", ["Tank"] = "坦克", ["Healer"] = "治療", ["Melee"] = "近戰",
        ["Physical ranged"] = "遠程物理", ["Caster"] = "遠程魔法",
        ["PLD"] = "騎士", ["WAR"] = "戰士", ["DRK"] = "暗黑騎士", ["GNB"] = "絕槍戰士",
        ["WHM"] = "白魔法師", ["SCH"] = "學者", ["AST"] = "占星術士", ["SGE"] = "賢者",
        ["MNK"] = "武僧", ["DRG"] = "龍騎士", ["NIN"] = "忍者", ["SAM"] = "武士",
        ["RPR"] = "鐮刀師", ["VPR"] = "蝰蛇劍士",
        ["BRD"] = "吟遊詩人", ["MCH"] = "機工士", ["DNC"] = "舞者",
        ["BLM"] = "黑魔法師", ["SMN"] = "召喚士", ["RDM"] = "赤魔法師", ["PCT"] = "繪靈法師",
        ["Gcd"] = "公共冷卻", ["OffGcd"] = "插技", ["Reassemble"] = "整備",
        ["ContinueOverheatSingleTarget"] = "繼續單體過熱", ["ContinueOverheatArea"] = "繼續群體過熱",
        ["UsePreparedTool"] = "使用已整備的機械技能", ["UseDrill"] = "鑽頭",
        ["UseAirAnchor"] = "空氣錨", ["UseChainsaw"] = "迴轉飛鋸", ["UseExcavator"] = "掘進機",
        ["UseFullMetalField"] = "全金屬爆發", ["ContinueCombo"] = "繼續連擊",
        ["UseWildfire"] = "野火", ["ActivateHypercharge"] = "超荷", ["DeployAutomatonQueen"] = "部署後式自走人偶",
        ["UseSingleTargetChargeAction"] = "使用單體充能技能", ["UseAreaChargeAction"] = "使用群體充能技能",
        ["UseBarrelStabilizer"] = "槍管加熱", ["UseAreaFiller"] = "群體填充技",
        ["Split Shot"] = "分裂彈", ["Slug Shot"] = "獨頭彈", ["Clean Shot"] = "狙擊彈",
        ["Heated Split Shot"] = "熱分裂彈", ["Heated Slug Shot"] = "熱獨頭彈", ["Heated Clean Shot"] = "熱狙擊彈",
        ["Heat Blast"] = "熱衝擊", ["Blazing Shot"] = "熾熱射擊", ["Hypercharge"] = "超荷", ["Drill"] = "鑽頭",
        ["Hot Shot"] = "熱彈", ["Air Anchor"] = "空氣錨", ["Chain Saw"] = "迴轉飛鋸", ["Excavator"] = "掘進機",
        ["Rook Autoturret"] = "車式浮空砲塔", ["Automaton Queen"] = "後式自走人偶",
        ["Gauss Round"] = "虹吸彈", ["Double Check"] = "雙重將軍", ["Ricochet"] = "彈射", ["Checkmate"] = "將死",
        ["Fast Blade"] = "Fast Blade（單體起手）", ["Riot Blade"] = "Riot Blade（單體二段）",
        ["Rage of Halone"] = "Rage of Halone（單體終段）", ["Royal Authority"] = "Royal Authority（單體終段）",
        ["Total Eclipse"] = "Total Eclipse（群體起手）", ["Prominence"] = "Prominence（群體二段）",
        ["Holy Spirit"] = "聖靈", ["Holy Circle"] = "聖環",
        ["Confiteor"] = "Confiteor（魔法連段）", ["Blade of Faith"] = "Blade of Faith（魔法連段）",
        ["Blade of Truth"] = "Blade of Truth（魔法連段）", ["Blade of Valor"] = "Blade of Valor（魔法連段）",
        ["Heavy Swing"] = "Heavy Swing（單體起手）", ["Maim"] = "Maim（單體二段）",
        ["Storm's Path"] = "Storm's Path（單體終段）", ["Storm's Eye"] = "Storm's Eye（傷害增益）",
        ["Fell Cleave"] = "Fell Cleave（單體消耗獸魂）", ["Decimate"] = "Decimate（群體消耗獸魂）",
        ["Hard Slash"] = "Hard Slash（單體起手）", ["Syphon Strike"] = "Syphon Strike（單體二段）", ["Souleater"] = "Souleater（單體終段）",
        ["Keen Edge"] = "Keen Edge（單體起手）", ["Brutal Shell"] = "Brutal Shell（單體二段）", ["Solid Barrel"] = "Solid Barrel（單體終段）",
        ["Burst Strike"] = "爆發擊", ["Fated Circle"] = "命運之環", ["Double Down"] = "倍攻", ["No Mercy"] = "無情",
        ["Technical Step"] = "技巧舞步", ["Standard Finish"] = "標準舞步終結",
        ["Double Standard Finish"] = "雙重標準舞步終結", ["Technical Finish"] = "技巧舞步終結",
        ["Quadruple Technical Finish"] = "四重技巧舞步終結",
        ["Emboite"] = "紅色舞步", ["Entrechat"] = "藍色舞步", ["Jete"] = "綠色舞步", ["Pirouette"] = "黃色舞步",
        ["The Wanderer's Minuet"] = "放浪神的小步舞曲", ["Mage's Ballad"] = "賢者的敘事謠", ["Army's Paeon"] = "軍神的讚美歌",
        ["Venomous Bite"] = "毒咬箭", ["Caustic Bite"] = "烈毒咬箭", ["Windbite"] = "風蝕箭", ["Stormbite"] = "狂風蝕箭", ["Iron Jaws"] = "伶牙俐齒",
        ["Empyreal Arrow"] = "九天連箭", ["Sidewinder"] = "側風誘導箭",
        ["Wildfire"] = "野火", ["Spread Shot"] = "散射", ["Scattergun"] = "霰彈槍",
        ["Auto Crossbow"] = "自動弩", ["Bioblaster"] = "生化槍",
        ["Heavy Shot"] = "強力射擊", ["Burst Shot"] = "爆發射擊", ["Quick Nock"] = "連珠箭",
        ["Ladonsbite"] = "龍牙箭", ["Straight Shot"] = "直線射擊", ["Refulgent Arrow"] = "輝煌箭",
        ["Shadowbite"] = "影噬箭", ["Apex Arrow"] = "絕峰箭", ["Blast Arrow"] = "爆破箭",
        ["Pitch Perfect"] = "完美音調", ["Bloodletter"] = "失血箭", ["Heartbreak Shot"] = "碎心箭",
        ["Rain of Death"] = "死亡箭雨", ["Wanderer"] = "放浪神的小步舞曲",
        ["Mage"] = "賢者的敘事謠", ["Army"] = "軍神的讚美歌",
        ["WanderersMinuet"] = "放浪神的小步舞曲", ["MagesBallad"] = "賢者的敘事謠", ["ArmysPaeon"] = "軍神的讚美歌",
        ["Cascade"] = "瀑瀉", ["Fountain"] = "噴泉", ["Windmill"] = "風車", ["Bladeshower"] = "落刃雨",
        ["Fountainfall"] = "墜瀑", ["Reverse Cascade"] = "逆瀑", ["Bloodshower"] = "落血雨",
        ["Rising Windmill"] = "升風車", ["Saber Dance"] = "劍舞", ["Dance of the Dawn"] = "黎明之舞",
        ["Standard Step"] = "標準舞步", ["Tillana"] = "提拉納", ["Starfall Dance"] = "流星舞",
        ["Last Dance"] = "終末舞步", ["Finishing Move"] = "終結舞技",
        ["Fan Dance"] = "扇舞・序", ["Fan Dance II"] = "扇舞・破", ["Fan Dance III"] = "扇舞・急", ["Fan Dance IV"] = "扇舞・終",
        ["SingleCombo"] = "單體連擊", ["AreaCombo"] = "群體連擊", ["SingleFiller"] = "單體填充技", ["AreaFiller"] = "群體填充技",
        ["HolySpirit"] = "聖靈", ["HolyCircle"] = "聖環", ["Sheltron"] = "盾陣",
        ["BeastSingleSpender"] = "消耗獸魂（單體）", ["BeastAreaSpender"] = "消耗獸魂（群體）",
        ["InnerRelease"] = "原初的解放", ["Infuriate"] = "戰嚎", ["Bloodspiller"] = "血濺",
        ["Quietus"] = "寂滅", ["Edge"] = "暗影鋒", ["Flood"] = "暗影波動", ["TheBlackestNight"] = "至黑之夜",
        ["BurstStrike"] = "爆發擊", ["FatedCircle"] = "命運之環", ["GnashingFang"] = "烈牙",
        ["DoubleDown"] = "倍攻", ["Continuation"] = "續劍", ["NoMercy"] = "無情",
        ["SingleDamage"] = "單體傷害", ["AreaDamage"] = "群體傷害", ["SingleHealingSpell"] = "單體治療法術",
        ["PartyHealingSpell"] = "隊伍治療法術", ["AfflatusSolace"] = "安慰之心", ["AfflatusRapture"] = "狂喜之心",
        ["AfflatusMisery"] = "苦難之心", ["Tetragrammaton"] = "神名", ["Assize"] = "法令", ["PresenceOfMind"] = "神速詠唱",
        ["Lustrate"] = "生命活性法", ["Indomitability"] = "不屈不撓之策", ["Aetherflow"] = "以太超流",
        ["EnergyDrain"] = "能量吸收", ["ChainStratagem"] = "連環計", ["EssentialDignity"] = "先天稟賦",
        ["CelestialOpposition"] = "天星對沖", ["Divination"] = "占卜", ["Druochole"] = "靈橡清汁",
        ["Ixochole"] = "寄生清汁", ["Rhizomata"] = "根素", ["Toxikon"] = "發炎", ["Phlegma"] = "發炎性攻擊",
        ["Xenoglossy"] = "異言", ["Foul"] = "穢濁", ["FirePhaseSpell"] = "星極火法術",
        ["IcePhaseSpell"] = "靈極冰法術", ["Amplifier"] = "增幅器", ["DemiSummon"] = "半神召喚",
        ["ElementalSummon"] = "晶石召喚", ["ElementalSpell"] = "晶石法術", ["EnergySiphon"] = "能量虹吸",
        ["Fester"] = "潰爛爆發", ["Painflare"] = "痛苦核爆", ["MeleeStarter"] = "近戰連擊起手",
        ["AreaMeleeStarter"] = "群體近戰起手", ["MeleeFollowUp"] = "近戰連擊後續", ["Verholy"] = "赤神聖",
        ["Verflare"] = "赤核爆", ["ScorchOrResolution"] = "焦熱／決斷", ["Embolden"] = "鼓勵",
        ["CometInBlack"] = "黑色彗星", ["HolyInWhite"] = "白色神聖", ["SubtractivePalette"] = "減色調和", ["StarryMuse"] = "星空構想",
        ["MasterfulBlitz"] = "必殺技", ["SingleChakra"] = "消耗鬥氣（單體）", ["AreaChakra"] = "消耗鬥氣（群體）", ["Brotherhood"] = "義結金蘭",
        ["Geirskogul"] = "武神槍", ["Nastrond"] = "死者之岸", ["Stardiver"] = "墜星衝", ["BattleLitany"] = "戰鬥連禱",
        ["Ninjutsu"] = "忍術", ["SingleNinki"] = "消耗忍氣（單體）", ["AreaNinki"] = "消耗忍氣（群體）", ["Bunshin"] = "分身之術",
        ["Iaijutsu"] = "居合術", ["TsubameGaeshi"] = "燕返", ["Shinten"] = "震天", ["Kyuten"] = "九天",
        ["ShroudFollowUp"] = "夜遊魂後續技", ["BloodStalk"] = "隱匿揮割", ["GrimSwathe"] = "暴食揮割",
        ["Enshroud"] = "夜遊魂", ["Reawaken"] = "祖靈降臨", ["ReawakenFollowUp"] = "祖靈降臨後續技", ["SerpentsIre"] = "蛇靈氣",
        ["Resource is capped."] = "資源已達上限。", ["Health is zero."] = "血量為零。",
        ["Multiple mitigation effects reported; review overlap."] = "偵測到多個減傷效果，請檢查是否重疊。",
        ["MP is below the configured reserve."] = "MP 低於設定的保留值。",
        ["Soul Voice is capped."] = "靈魂之聲已滿。", ["No remaining song duration."] = "目前沒有剩餘的歌曲時間。",
        ["Remaining song duration exceeds the configured comparison interval."] = "歌曲剩餘時間超出設定的比較區間。",
        ["Esprit is capped."] = "伶俐量譜已滿。", ["Fourfold Feathers are capped."] = "幻扇已滿。",
        ["Dance sequence is active."] = "舞步進行中。",
        ["Overheat: consider Blazing Shot for a single target."] = "過熱中：單體可考慮熾熱射擊。",
        ["Overheat: consider Heat Blast for a single target."] = "過熱中：單體可考慮熱衝擊。",
        ["Heat can pay for Hypercharge. Check the hotbar before using it."] = "熱量足夠使用超荷，施放前請確認快捷列。",
        ["Battery can deploy Automaton Queen."] = "電量足夠部署後式自走人偶。",
        ["Battery can deploy Rook Autoturret."] = "電量足夠部署車式浮空砲塔。",
        ["Combat target is unavailable."] = "目前沒有可用的戰鬥目標。",
        ["No verified semantic GCD candidate is ready."] = "尚無確認就緒的公共冷卻技能。",
        ["Continue the active Overheat sequence with its AoE action."] = "用群體技能繼續過熱循環。",
        ["Continue the active Overheat sequence with its single-target action."] = "用單體技能繼續過熱循環。",
        ["Use the highest-priority ready tool for the selected target mode."] = "依目標模式使用優先級最高且已就緒的機械技能。",
        ["Continue the AoE combo."] = "繼續群體連擊。", ["Continue the single-target combo."] = "繼續單體連擊。",
        ["Global cooldown is not ready."] = "公共冷卻尚未就緒。",
        ["Wildfire is enabled and the target is valid."] = "野火已啟用，且目標有效。",
        ["Barrel Stabilizer is ready and its Hypercharged status is not already active."] = "槍管加熱已就緒，超荷狀態未生效。",
        ["Battery meets the configured Queen deployment threshold."] = "電量已達後式自走人偶的部署門檻。",
        ["Heat meets the configured Hypercharge threshold."] = "熱量已達設定的超荷門檻。",
        ["Use a ready single-target charge action under the configured charge policy."] = "依充能設定施放已就緒的單體技能。",
        ["Use a ready area charge action under the configured charge policy."] = "依充能設定施放已就緒的群體技能。",
        ["No eligible off-global-cooldown action is ready."] = "沒有可插入的技能已就緒。",
        ["Only one legal weave slot is available; lower-priority oGCD candidates were deferred."] = "只剩一個可用的插技時機，延後較低優先的技能。",
        ["No second eligible off-global-cooldown action is ready."] = "沒有第二個可插入的技能。",
    };

    private static readonly Dictionary<string, string> LookFamilies = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Neutral"] = "中性", ["Liquid"] = "流光", ["Eorzea"] = "艾奧澤亞", ["Aurora"] = "極光",
        ["Classic"] = "經典", ["Minimal"] = "極簡", ["High contrast"] = "高對比",
        ["Retro"] = "復古", ["Catppuccin"] = "貓咖", ["Nord"] = "北歐",
        ["Clear Blue"] = "透明藍", ["Clear Grey"] = "透明灰", ["Clear Green"] = "透明綠", ["Clear Pink"] = "透明粉",
    };

    internal static string Label(string value)
    {
        const string prepared = "Spend Reassemble on ";
        if (value.StartsWith(prepared, StringComparison.Ordinal))
            return $"在{Label(value[prepared.Length..].TrimEnd('.'))}上消耗整備。";
        return Labels.GetValueOrDefault(value, value);
    }

    internal static string LookName(string persistedName)
    {
        var light = persistedName.EndsWith(" Light", StringComparison.OrdinalIgnoreCase);
        var key = light ? persistedName[..^6] : persistedName;
        return LookFamilies.TryGetValue(key, out var name) ? $"{name}・{(light ? "淺色" : "深色")}" : persistedName;
    }

    internal static string YesNo(bool value) => value ? "是" : "否";
    private const string Glyphs = "→　、。「」・一三上下不且並中主之九也事二亞亡人介仍代令以任伍估伴伶位低何作你使例供依俐保個倍倒值停側偵偶備傷僅僧優元充先光克入內全兩公共典冊再冰冷出刀刃分切列初到制則前剩割劍力功加動勵化北匿區升半卜占卡印即卻原及取口古只召可各合同名向吟否含吸命和咖咬員唯唱啟喚喜單器噬噴嚎四回國圍在地均坦型域執塔填境墜增士外多夜夠天太失奧女好始字存學安完定室害家容寂寄察實射將專尋對導小尚就居屈層屬岸峰工左巧巨已師幅幻序度延建式引弩強彈彗影待後得從復循心必忍快急性怪情想態慮慰或戰戲扇手才找技把拉持指挑捷掘接控提插換揮援搜撓擇擊操擎據擬支收改攻放效敏敘散整敵數料斷方於施明星是時晶暗暴曉曲更最會有服期未末本板果查核根條械業極構槍標模機橡檔檢檻次歌歐止正此步武歸死段殺毒比毛氣汁求決沒沖治泉法波活流浪浮消涵深淺清減測源準溢滅滿漆潰澤濁濺瀉瀑火灰炎為烈無焦煌照熱熾燕爆爛版牙物狀狂狙獨獸王玩珠理環生用由留異疊痛療登發白的益目直相盾看石砲破碎確碼示祖神禱秒移程稟積穢空窗符第等策管箭範簡粉系紀紅納級素累終結絕經綠維緒線總繪繼續置署美群義羽考者耗聖聲職能臨自至與舞色艾苦荷落蓋藍藏蘭虹蛇蝕蝰血行術衝表裂製複要見視覽觀角解言計訊記設診註評詠試詩該認誘誤調請謠證譜議讀變讚貓資賢賦赤走起超足跑距跳身車軍較輝輸轉近返迴送逆透這通速連進遊運過達遠選部都配釁重野量金鋒鋸錄錨錯鎖鐮鑽門閉開間關降限陣除隊階際隱集雙離難雨零電需震霰靈非面音響頁預頭顧顯風飛食餘騎驗體高鬥魂魔黃黎黑鼓齒龍（），／：；＝｜允免助圖編號許跟輔輯途避隨類基拖按裡貼鍵世套展所片界礎稱須";

    internal static UnicodeRange[] FontRanges()
    {
        var ranges = new List<UnicodeRange> { new(0x20, 0x60), new(0xA0, 0x60), new(0x2000, 0x70) };
        foreach (var c in Glyphs)
            ranges.Add(new UnicodeRange(c, 1));
        return ranges.ToArray();
    }
}
