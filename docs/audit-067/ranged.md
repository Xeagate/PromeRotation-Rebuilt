# 0.1.67 嚴格重核｜吟遊詩人、舞者

**權重與證據：**The Balance 為循環與時機主參考；RSR 與 Prome 公開提供者用於交叉核對原生技能、量譜與就緒；官方現行職業指南及 Action 資料覆核版本。下列為程式可追溯的觸發、選擇與送出條件，不代表國際服已驗收、完全等效或最佳傷害。

## 來源

- **吟遊詩人：**The Balance [開場](https://www.thebalanceffxiv.com/jobs/ranged/bard/openers/)、[基礎循環與軍神的讚美歌](https://www.thebalanceffxiv.com/jobs/ranged/bard/basic-guide/)、[進階爆發](https://www.thebalanceffxiv.com/jobs/ranged/bard/advanced-guide/)、[練級](https://www.thebalanceffxiv.com/jobs/ranged/bard/leveling-guide/)；[官方指南](https://na.finalfantasyxiv.com/jobguide/bard/)；RSR [BRD_Reborn，ab85a41](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Ranged/Bard/BRD_Reborn.cs)；Prome 登錄 PRACR [Bard 開場](https://github.com/kanyeishere/PRACR/tree/d8ff0f825bfae59d008bb9a0afef7aaaa4e56c19/Bard/Opener)、[判定器](https://github.com/kanyeishere/PRACR/tree/d8ff0f825bfae59d008bb9a0afef7aaaa4e56c19/Bard/Action)。查閱的 MirukuACR 版本無 Bard 對照，不能以其舞者 profile 代替。
- **舞者：**The Balance [開場](https://www.thebalanceffxiv.com/jobs/ranged/dancer/openers/)、[短 GCD 與重複爆發](https://www.thebalanceffxiv.com/jobs/ranged/dancer/advanced-guide/)、[練級](https://www.thebalanceffxiv.com/jobs/ranged/dancer/leveling-guide/)；[官方指南](https://na.finalfantasyxiv.com/jobguide/dancer/)；RSR [DNC_Reborn，ab85a41](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Ranged/Dancer/DNC_Reborn.cs)；Prome 登錄的 [PRACR 舞步開場](https://github.com/kanyeishere/PRACR/blob/d8ff0f825bfae59d008bb9a0afef7aaaa4e56c19/Dancer/Prome/DancerOpeners.cs)及 [MirukuACR 舞者，6aa940d](https://github.com/MilkVio/MirukuACR/tree/6aa940d972eb16822c96cc637ee04c8558f03de7/MilkVio/DPS/Dancer)。
- [Prome 社群登錄表，bc2ebc1](https://github.com/PromeRotation/PromeRotation-CommunityRegistry/blob/bc2ebc155c1cd0b91f13fc6ca48e7599ba92aad0/Verified/VerifiedOpenSourceACR.json)只定位公開提供者。沒有載入外部 ACR 或移植其倒數腳本。

## 吟遊詩人

| 場景 | 觸發 → 原始／替換與就緒 → 送出 | 差異或未驗收 |
|---|---|---|
| **滿級開場** | 已進 PvE、敵人有效 → Stormbite／Caustic Bite 按自己的 DoT 缺口補，歌空時可用的小步舞曲列 3559 優先。合法插技中優先 Battle Voice、符合 Coda 及團輔條件的 Radiant Finale，再考慮 Raging Strikes／Barrage。共鳴箭／返場是獨立原生列，以自己的 3862／3863 狀態與敵人上實際就緒送出，不偽造熱鍵替換。 | 不固定逐鍵開場；藥水、與團隊第一個爆發同步及 DoT 快照未實測。 |
| **重複爆發** | 下一首原生可用才從 Minuet／Ballad ≤3 秒或 Paeon ≤12 秒接歌；先消耗快結束的 Pitch Perfect。靈魂吟唱滿或觀察爆發達 ≥80，及 Lv86+ 已啟用爆破箭、Ballad 剩 18–22 秒又無即將可用的戰鬥之聲，才送就緒的 Apex；Blast 必須自身 2692 且 Apex 原生替換到 PvE 25784。**本版修正：**觀察到 Army’s Paeon 尚未結束且 4 層，名目 GCD 即使仍約 2.10 秒也只給一個合法插技；滿層外不強套。 | 兩輪爆發、Army’s Muse、不同延遲與斷檔尚待木樁或團本。 |
| **單體** | 檢查自己的風／毒 DoT → 缺一補一；都還在且即將到期，Iron Jaws 原生可用才刷新。非維持時用 Heavy Shot／Burst Shot 或 Straight Shot／Refulgent Arrow 的有效原生列；Empyreal 與共享充能各走技能開關／就緒／插技，後者送出前再驗實際充能。 | 血量是是否掛 DoT 的啟發式，非預測擊殺時間。 |
| **AoE** | 群體模式 → Wide Volley 36974／Shadowbite、Quick Nock／Ladonsbite、Rain of Death 認原生列與敵方可用；對應候選不可用才用單體備援。直線 Apex／Blast 及高階觸發不改目標。 | 無自動走位使錐形、直線命中最大化；無群體逐目標掛 DoT。 |
| **同步** | Lv25 廣域群射→72 影噬箭使用實際替換；Lv30–39 或只開一首歌，歌已結束且唯一原生列重新就緒時可重唱，尚在唱不重啟。高階技能未習得、停用、替換或狀態不足皆不能送；未達 Lv86 不啟用中段 80 Apex 規則。 | 同步、職業任務與掉線重連待客戶端驗證。 |

## 舞者

| 場景 | 觸發 → 原始／替換與就緒 → 送出 | 差異或未驗收 |
|---|---|---|
| **滿級開場** | 先進 PvE 戰鬥；自身 1821 不在且 Technical 就緒／即將就緒，能用 Finishing Move（3868 + Standard Step 原生替換）就補，否則可用 Standard Step；兩者都無不硬等 Technical。量譜取實際 NextStep、對照合法原生列與其 ActionStatus，完成舞步才送原生終結。 | 參考倒數預舞不複製；無戰鬥外自動施放、藥水、舞伴指派或手動預舞交接驗收。 |
| **重複爆發** | 本人 Technical Finish 1822 才接一般 Devilment；若即將可用則暫緩 Tillana。Tillana 需自身 2698、Technical Step 原生替換與 Esprit；Starfall 自身 2700；Dawn 自身 3869、Saber Dance 替換且 ≥50 伶俐。Flourish 不覆蓋既有觸發。**本版修正：**插件已獲接受的 Standard／Technical 起舞、舞步、終結記錄短 GCD；即使一般技能 recast 取樣誤顯正常也不開第二個插技，成功送下個 GCD 才據其列重算。 | 短 GCD 限額是程式保護，不宣稱手動舞步皆可追蹤；兩輪爆發和舞伴生產 Esprit 待實測。 |
| **單體** | Cascade 確認上一環才接 Fountain；依自己觀察到的 Silken／Flourishing Symmetry/Flow 及 Reverse Cascade／Fountainfall 原生可用選擇。有伶俐才送 Saber Dance／Dawn；Feathers、Fan Dance III／IV 需合法插技及正確敵方目標。 | 不是每組舞伴與團輔條件的最優逐鍵 DPS。 |
| **AoE** | 群體模式 → Windmill→Bladeshower、Rising Windmill／Bloodshower 依法定觸發與半徑；Fan Dance II 半徑、原生合法插技，否則單體備援。已開始的無傷害舞步可跟量譜繼續，終結仍需正確原生列、完成數與有效目標距離 ≤15y。 | 無自動走入群怪或切換目標，極限半徑與敵人移動待實測。 |
| **同步** | Lv30 Fan Dance、Lv50 Fan Dance II 皆要羽毛與合法插技；低於 Lv62 不因尚未習得 Devilment 而保留羽毛。Lv70 Technical 與高階觸發以原生技能檢查為準。同步階段走同樣舞步送出判斷，不假設等級或技能任務齊全。 | 客戶端同步副本、玩家舞步與隊伍配合未驗收。 |

**共同送出路徑：**PvE、戰鬥中、有效活體敵人；依技能開關、原生替換與當前目標狀態建候選。RangedAutoRotation.Submit 在送出前重查輸出技能開關、該目標 ActionStatus，對充能技重查充能；UseAction 接受才紀錄。接受不等於伺服器確認命中。自體技能使用自體目的地，不改玩家選取目標。

**回歸落點：**[XaiverRangedAutoPolicyTests](../../tests/RotationEngine.SmokeTests/XaiverRangedAutoPolicyTests.cs) 驗證 Paeon 層數、DNC 短舞步原生列，及第一插可用、第二插拒絕、普通 GCD 仍能雙插。
