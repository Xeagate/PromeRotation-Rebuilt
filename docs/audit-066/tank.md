# 0.1.66 坦克 PvE 循環逐項核對

對照 [The Balance 坦克指南](https://www.thebalanceffxiv.com/jobs/tanks/)、官方英文職業技能表、RotationSolverReborn（RSR）固定提交 `ab85a41d0d1f9a009bbd45aacca3f55ab282eb90`，以及 [PromeRotation 社群登錄](https://github.com/PromeRotation/PromeRotation-CommunityRegistry) 指向的 MirukuACR-TC 公開程式（`3a4f9299474e658e6a80b67cfb11036b9bca789e`）。Miruku 的特定副本或測試起手不是通用指南，不能視為全套相同。The Balance 起手頁標記 PLD/WAR/GNB 為 7.4，DRK 為 7.5；技能等級、範圍、消耗和變形以官方技能表及實際客戶端驗證為準。

以下「已接線」只指檢查原始碼及離線測試。Xaiver 必須在已進入 PvE 戰鬥後人工啟動，現行單體/群怪是手動模式，不是 RSR 的敵數探測；不把預拉、藥水、位移、時間軸減傷或團隊完美對齊列為已完成。四職業皆待國際服實測。

## 騎士（PLD）

來源：[官方技能](https://na.finalfantasyxiv.com/jobguide/paladin/) · [The Balance 起手與循環](https://www.thebalanceffxiv.com/jobs/tanks/paladin/openers/) · [RSR：Fight or Flight 後的 Imperator](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Tank/Paladin/PLD_Reborn.cs#L147-L177) · [Miruku 通用起手](https://github.com/MilkVio/MirukuACR-TC/blob/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Tank/PLD/Opener/Opener_PLD_General.cs#L15-L30)。

- **起手：** 可在戰鬥內使用武器技起手。Fight or Flight 後須讀到自身狀態 76 才啟動 Requiescat/Imperator；若開關禁用 FoF，則允許可用的魔法起手。Miruku 明確排 Fast Blade → Riot Blade → Royal Authority → FoF → 魔法起手；Xaiver 使用即時優先序，並未保證第三個 GCD 後雙插，亦不預拉 Holy Spirit。
- **循環爆發：** 見到 Goring Blade Ready（3847）才考慮瀝血劍；Confiteor → Faith/Truth/Valor 走實際變形列，Blade of Honor 另需自己的 Ready（3831）及遊戲就緒。尚無根據下一個 Royal Authority 精確配存 Holy Spirit/Sepulchre 的二分鐘重播。
- **單體：** Fast Blade → Riot Blade → Rage of Halone/Royal Authority，加 Atonement → Supplication → Sepulchre、Divine Might（2673）或 Requiescat（1368）對應的 Holy Spirit。遠距不擋已有條件的 25y 法術；Shield Lob 只對已交戰目標且通過 20y 和原生就緒檢查。
- **群怪：** 近距 Total Eclipse → Prominence、可用的 Holy Circle；不以單體 Sword Oath 連段壓過手動群怪。在遠距情況不發自體範圍技能。
- **同步：** Halone/Royal Authority（60）、Spirits Within/Expiacion（86）、Requiescat/Imperator（96）有等級門與精確原生列回退；需驗收 54/60/68/80/96/100 等級、FoF 獨立關閉以及施放距離。

## 戰士（WAR）

來源：[官方技能](https://na.finalfantasyxiv.com/jobguide/warrior/) · [The Balance 起手](https://www.thebalanceffxiv.com/jobs/tanks/warrior/openers/) · [The Balance 資源與爆發](https://www.thebalanceffxiv.com/jobs/tanks/warrior/basic-guide/) · [RSR：Infuriate 與 Tempest 條件](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Tank/Warrior/WAR_Reborn.cs#L80-L113) · [Miruku Lv.100 絕伊甸主坦起手](https://github.com/MilkVio/MirukuACR-TC/blob/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Tank/WAR/Opener/WAR_100_FRU_MT_FA.cs#L12-L68)。

- **起手：** 開放且能建立 Surging Tempest（2677）時，先由 Storm's Eye 或 Mythril Tempest 建立增傷，再進 Berserk/Inner Release；不像 Miruku 的指定副本路線，不在開戰前或戰鬥中自動 Onslaught、Primal Rend。
- **循環爆發：** 冷卻、Beast Gauge、Inner Release/Berserk、Nascent Chaos（1897）同時檢查。Infuriate 須有真實可用充能、50 點資源空間且不能覆蓋 Nascent Chaos；已取得 Wrathful（3901）或 Ruination Ready（3834）時，可用已驗證的非位移後續，不因 Tempest 恰好結束而卡住。沒有保證每個小爆發皆對上實際團輔。
- **單體：** Heavy Swing → Maim → Storm's Eye（補增傷）或 Storm's Path，接 Inner Beast/Fell Cleave/Inner Chaos；可用 Upheaval，保留已取得的 Ruination。
- **群怪：** Overpower → Mythril Tempest；對應 Steel Cyclone/Decimate/Chaotic Cyclone、Orogeny，Orogeny 不可用時保留原生允許的 Upheaval。無動態敵數或打擊範圍覆蓋計算。
- **同步：** 檢查 Storm's Eye 50、Mythril Tempest 40、Inner Release 70、Primal Wrath 96、Ruination 100 前後。被停用或未學的後續需回到合法基礎技能；沒有自動補做職業任務或移位。

## 暗黑騎士（DRK）

來源：[官方技能](https://na.finalfantasyxiv.com/jobguide/darkknight/) · [The Balance 7.5 起手](https://www.thebalanceffxiv.com/jobs/tanks/dark-knight/openers/) · [RSR：爆發及血量消耗](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Tank/DarkKnight/DRK_Reborn.cs#L341-L379) · [Miruku Lv.100 絕伊甸主坦起手](https://github.com/MilkVio/MirukuACR-TC/blob/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Tank/DRK/Opener/DRK_100_FRU_MT.cs#L16-L60)。

- **起手：** 可用 Edge/Flood 啟動 Darkside；Living Shadow、Blood Weapon/Delirium、Salted Earth 等依技能就緒和狀態排程。Miruku 用固定 GCD 將 Salted Earth 和 Living Shadow 放在同一組；Xaiver 不是照秒執行該副本起手。
- **循環爆發：** 活影剩餘時間、實際團隊狀態和 Shadowbringer 充能決定儲備，Darkside/MP 保留及可預見溢出決定 Edge/Flood。Disesteem 需自身 Scorn（3837），保護已展開的強化 Delirium 連段；不保證任何隊伍的所有攻擊都能塞進同一輪增益。
- **單體：** Hard Slash → Syphon Strike → Souleater，Bloodspiller 及實際 Scarlet Delirium → Comeuppance → Torcleaver 變形；距離允許時走 Unmend。Salted Earth 為自身地點效果，Salt and Darkness 啟動仍需原生就緒及觀察到自身效果，不會推算先前地面傷害區域。
- **群怪：** 近距 Unleash → Stalwart Soul，Quietus/Impalement、Flood、Abyssal Drain。**本版修正：** 遠距群怪時，共用後援不得重新建立 Unleash，否則會搶走已驗證可用的 Unmend 並空打自身範圍。
- **同步：** 應比較低等 Delirium（1972）、熟練版變形（3836）、Blood Weapon（742）只提供回復的情況，以及活影未解鎖時仍可正常花資源；需遊戲內驗收 45/68/70/80/86/90/96/100。

## 絕槍戰士（GNB）

來源：[官方技能](https://na.finalfantasyxiv.com/jobguide/gunbreaker/) · [The Balance 起手](https://www.thebalanceffxiv.com/jobs/tanks/gunbreaker/openers/) · [RSR：Continuation 後續](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Tank/Gunbreaker/GNB_Reborn.cs#L70-L106) · [Miruku 測試起手](https://github.com/MilkVio/MirukuACR-TC/blob/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Tank/GNB/Opener/Opener_GNB_Simple.cs#L14-L30)。

- **起手：** 確認 Bloodfest 可加彈且不超過暫時容量才發，續接 No Mercy。Miruku 公開起手是測試用的短序列（亦先 Bloodfest 後 No Mercy）；The Balance 容許依副本調整 No Mercy，Xaiver 尚無一套可證明精確插技時序。
- **循環爆發：** 讀自身 Bloodfest（5051）和 No Mercy（1831）以及當前彈數/充能。Double Down 要兩彈；Ready to Reign（3840）或 Ready to Break（3886）快消失時可先用，已開始的實際原生連段先完成。高彈數的 Bloodfest 結束與二分鐘循環整套排序仍待重播，沒有固定秒表硬推。
- **單體：** Keen Edge → Brutal Shell → Solid Barrel，Burst Strike/Hypervelocity；Gnashing Fang → Savage Claw → Wicked Talon 和原生 Continuation 變形，Reign → Noble Blood → Lion Heart 的後兩段以實際變形判斷，不錯用 Gnashing 的 gauge step。
- **群怪：** Demon Slice → Demon Slaughter，Fated Circle → Fated Brand。Ready to Raze（3839）以自身為 0y 動作目標，實際 5y 傷害範圍借合法近距 PvE 錨點；Double Down、Reign 溢傷等仍由遊戲決定命中。不掃描敵數，不保證最大命中數。
- **同步：** 一般彈匣為 2（30）或 3（88），Bloodfest 暫時容量 4/6；Double Down 90、Fated Brand 96、Reign 100。需要遊戲內檢查原生行為及排隊是否隨等級同步；不把「預覽顯示可用」視為伺服器已出招。

本次新增 `tests/distribution/test_tank_ranged_fallback_wiring.py` 驗證遠距時共用回退不覆蓋 Unmend；此為程式接線測試，不是國際服木人、連續兩輪爆發或多人群怪的遊戲實測。
