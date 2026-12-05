# Xaiver 21 職 PvE 對照巡檢

參照 [MirukuACR 原始碼固定版本](https://github.com/MilkVio/MirukuACR/tree/6aa940d972eb16822c96cc637ee04c8558f03de7)。這是針對國服高難內容的 **PvE** 參考，README 職業表與目前目錄不完全一致：固定版本可找到 **19 個職業的 Rotation 實作**，包括 README 未列出的絕槍戰士與狩魂者；黑魔法師只有資料定義，詩人沒有循環模組。未複製任何程式碼，也沒有套用國服起手、技能 ID、特定副本的時間軸或其 AoE 取捨。

每職查讀該職決策入口／排序及 Xaiver 對應工作路徑；表格列的是本輪可以定位的核對重點，不表示已證明所有實戰排序等價。缺少循環的兩職以官方國際服行為與 Xaiver 既有回歸為主，RSR 的 PvP 程式只供比對模式邊界，不替代 PvE。

| 職業 | MirukuACR 路徑（相對於 `MilkVio/`） | 本輪對照焦點與處置 |
|---|---|---|
| 騎士 PLD | `Tank/PLD` | 安魂階段與普通連段是分開的 GCD 決策；保留 Xaiver 自身的聖靈、聖環及術式可用條件。 |
| 戰士 WAR | `Tank/WAR` | 原初解放、戰嚎和崩裂分開判斷；核對消耗門檻及單體／範圍分支，不套高難起手。 |
| 黑暗騎士 DRK | `Tank/DRK` | 先處理暗影鋒溢出，再排爆發技能；保留 Xaiver 的 MP 底線、血量譜及範圍判斷。 |
| 絕槍戰士 GNB | `Tank/GNB` | README 未列，但原始碼有烈牙、續劍與獅心路徑。保留 Xaiver 的彈藥與變招條件，不移植參考庫的簡易起手。 |
| 白魔法師 WHM | `Healer/WHM` | 參考神速、法令、持續傷害和填充的排程；不能拿高難輸出優先序取代 Xaiver 的保命判定。 |
| 學者 SCH | `Healer/SCH` | 連環計、以太超流、能量吸收分開；保留 Xaiver 緊急治療與結餘資源的優先權。 |
| 占星術士 AST | `Healer/AST` | 光速、占卜、發卡和抽卡獨立判斷；卡片及治療仍依 Xaiver 的可用性與隊伍狀況。 |
| 賢者 SGE | `Healer/SGE` | 區分心神風息、均衡和攻擊；保留 Xaiver 的盾、蛇膽及毒蛇刺判定，不套參考庫的特定預鋪。 |
| 武僧 MNK | `DPS/Monk` | 震腳、必殺技及鬥氣分開；保留 Xaiver 的實際變招與量譜狀態，不照抄特定等級同步方案。 |
| 龍騎士 DRG | `DPS/Dragoon` | 比對戰鬥連禱、高跳後續及龍血技能；保留 Xaiver 的後續變招防擠壓和位移選項。 |
| 忍者 NIN | `DPS/Ninja` | 介毒、攻其百雷、天地人和生殺有各自條件。上游註冊順序不是固定施放順序，不直接覆蓋 Xaiver 的 60／120 秒與已就緒忍術判定。 |
| 武士 SAM | `DPS/Samurai` | 參考奧義、殘心、劍氣及明鏡分工；居合仍依 Xaiver 的真實技能形態及劍閃。 |
| 狩魂者 RPR | `DPS/Reaper` | README 未列，但有附體連擊、資源與投影程式。核對附體優先和收尾，PvP 仍與 PvE 相互獨立。 |
| 毒蛇劍士 VPR | `DPS/Viper` | 雙牙、蛇尾與祖靈變招有獨立求解；保留 Xaiver 依實際狀態和變更後技能銜接，不盲換等級同步起手。 |
| 詩人 BRD | 無公開循環 | 改用 [國際服指南](https://na.finalfantasyxiv.com/jobguide/bard/)；Xaiver 回歸保留九天連箭優先、碎心箭充能及歌曲可調，並驗證單體／範圍分支。 |
| 機工士 MCH | `DPS/Machinist` | 比對熱量保護與電量共用時序；v0.1.96.0 已落地「新超荷不能擠掉可救的掘地飛輪」，保留 100 電與既有溢出規則。 |
| 舞者 DNC | `DPS/Dancer` | 結束舞步、進行中舞步及扇舞分層；保留 Xaiver 正在跳舞時優先完成與資源判斷。 |
| 黑魔法師 BLM | `DPS/BlackMage/BLMData`，只有資料 | 改用 [國際服指南](https://na.finalfantasyxiv.com/jobguide/blackmage/)；檢查 Xaiver 火／冰、悖論與通曉分支。沒有拿 PvP 的 Fire III／IV 演練當 PvE 驗證。 |
| 召喚師 SMN | `DPS/Summoner` | 灼熱之光、召喚後能力與以太超流分開；保留 Xaiver 實際召喚獸、神召喚狀態及移動條件。 |
| 赤魔法師 RDM | `DPS/RedMage` | 比對魔法劍後決斷／焦熱優先於填充；保留 Xaiver 的雙色魔元與依變招接續。 |
| 繪靈法師 PCT | `DPS/Pictomancer` | 參考彩繪、構想、減色和錘子期限分工；保留 Xaiver 的變招查證與可讀條條件。 |

## 可重現驗證

`dotnet run --project tests/RotationEngine.SmokeTests` 包含 21 職各 10 個 PvE 模擬條件（單體、範圍、空資源、滿資源、僅 GCD、僅 oGCD、全鎖、脫戰、技能未就緒、無敵對目標），共 210 組、逐組兩次。僅 GCD 時不能回傳 oGCD，僅 oGCD 時不能回傳 GCD；無目標不一律禁止治療或自保。用不同的 PvP 路由另跑 84 組／168 次。這些是決策驗證，不代表已驗收各職國際服載入、每個職業起手、實際傷害或木人測試。
