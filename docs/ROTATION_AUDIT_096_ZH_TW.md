# XaiverRotation v0.1.96.0 回歸說明

## PvE 機工士
[MirukuACR 的機工士熱量規則](https://github.com/MilkVio/MirukuACR/blob/6aa940d972eb16822c96cc637ee04c8558f03de7/MilkVio/DPS/Machinist/Planning/MachinistHeatPlanner.cs)會先檢查熱循環能否保住快到期的變招。[電量規劃器](https://github.com/MilkVio/MirukuACR/blob/6aa940d972eb16822c96cc637ee04c8558f03de7/MilkVio/DPS/Machinist/Planning/MachinistBatteryPlanner.cs)也讓熱量與電量使用同一條可安排技能的時間線。Xaiver 不匯入其原始碼、組件或國服數值，只參照這兩個設計概念。

- 掘地飛輪已確認可在下一個 GCD 使用，但一輪新超荷會讓它到期時，先延後超荷。沒有觀測到變招、來不及在下一個 GCD 使用、有效時間足夠，或已經過熱時，不會因這條規則額外等待或取消正在進行的過熱。
- 電量預測共用同一條保護規則。原有工具冷卻門檻、90＋20 溢出優先及滿電機器人目標不變。沒有移植 MirukuACR 的召喚最佳化或把國服高難循環套到 PvP。

## PvP 離線演練
| 職業 | 修正後的演練連段 |
|---|---|
| [絕槍戰士](https://na.finalfantasyxiv.com/jobguide/gunbreaker/#pvp) | Gnashing Fang → Savage Claw → Wicked Talon |
| [黑魔法師](https://na.finalfantasyxiv.com/jobguide/blackmage/#pvp) | Fire → Fire III → Fire IV |
| [赤魔法師](https://na.finalfantasyxiv.com/jobguide/redmage/#pvp) | Enchanted Riposte → Enchanted Zwerchhau → Enchanted Redoublement → Scorch |
| [毒蛇劍士](https://na.finalfantasyxiv.com/jobguide/viper/#pvp) | Uncoiled Fury → Uncoiled Twinfang → Uncoiled Twinblood |

最後幾段各自要求上一段、冷卻與窗口；過期或用完後消失。示範會計算剩餘時間是否足以打完整段，並保留下一個可接的 GCD。只對已確認可穿防的動作保留正常演練分數；其餘依現有離線防禦規則處理。回合、插入額度與得分維持演練用途，不是遊戲數值。

## 驗收
執行 21 職專項、84 個情境／168 次重跑，新增四職完整連段、期限、穿防、窗口不夠長及機工士快到期變招案例。原有 PvE、時間軸、外觀、更新格式、Windows 與 API 15 照常回歸。未實測國際服插件安裝與戰鬥；PvP 功能維持離線，不送出遊戲技能。
