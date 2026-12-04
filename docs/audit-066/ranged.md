# 0.1.66｜遠程物理：吟遊詩人、舞者

以下「已核對」表示讀過公開參考及 Xaiver 的 Lv / 技能列 / 可用性 / 優先序接線。新增 C# 測試驗證離散輸入，不是遊戲錄影，不代表同傷害、相同逐鍵序列或國際服驗收。機工士由另一節記錄。

## 參照版本

- 吟遊詩人：[官方職業指南](https://na.finalfantasyxiv.com/jobguide/bard/)、The Balance [開場](https://www.thebalanceffxiv.com/jobs/ranged/bard/openers/)、[進階及絕峰箭資源循環](https://www.thebalanceffxiv.com/jobs/ranged/bard/advanced-guide/)、[練級](https://www.thebalanceffxiv.com/jobs/ranged/bard/leveling-guide/)，RSR [BRD_Reborn，ab85a41](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Ranged/Bard/BRD_Reborn.cs)。Prome 登錄的 PRACR 吟遊詩人有[開場變體](https://github.com/kanyeishere/PRACR/tree/d8ff0f825bfae59d008bb9a0afef7aaaa4e56c19/Bard/Opener)及[獨立判定器](https://github.com/kanyeishere/PRACR/tree/d8ff0f825bfae59d008bb9a0afef7aaaa4e56c19/Bard/Action)，本次以 d8ff0f8 為參照；MirukuACR 此次參照版本未找到吟遊詩人。
- 舞者：[官方職業指南](https://na.finalfantasyxiv.com/jobguide/dancer/)、The Balance [開場](https://www.thebalanceffxiv.com/jobs/ranged/dancer/openers/)、[進階與短 GCD](https://www.thebalanceffxiv.com/jobs/ranged/dancer/advanced-guide/)、[練級](https://www.thebalanceffxiv.com/jobs/ranged/dancer/leveling-guide/)，RSR [DNC_Reborn](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Ranged/Dancer/DNC_Reborn.cs)及 [ChurinDNC](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Ranged/Dancer/ChurinDNC.cs)。Prome 登錄的 [PRACR 舞步開場](https://github.com/kanyeishere/PRACR/blob/d8ff0f825bfae59d008bb9a0afef7aaaa4e56c19/Dancer/Prome/DancerOpeners.cs)及 [MirukuACR 舞者開場與判定器，6aa940d](https://github.com/MilkVio/MirukuACR/tree/6aa940d972eb16822c96cc637ee04c8558f03de7/MilkVio/DPS/Dancer)皆有實作；兩者的出戰前舞步、可切換策略不是 Xaiver 已實作功能。
- [Prome 社群登錄表，bc2ebc1](https://github.com/PromeRotation/PromeRotation-CommunityRegistry/blob/bc2ebc155c1cd0b91f13fc6ca48e7599ba92aad0/Verified/VerifiedOpenSourceACR.json)用於定位公開提供者。登錄本身不是戰鬥序列，不等於採用或載入外部 ACR。

## 吟遊詩人（BRD）

| 項目 | Xaiver 已核對與本版變更 | 仍需驗收／差異 |
|---|---|---|
| **Lv100 開場** | PvE 戰鬥內，用單體目標上的自有 Stormbite／Caustic Bite 與可用的 Iron Jaws；原生歌表優先 Wanderer’s Minuet，歌後可插 Battle Voice → Radiant Finale → Raging Strikes，Barrage、Resonant Arrow、Radiant Encore 依自己的準備狀態和實際就緒。普通三層 Pitch Perfect 不壓過就緒團輔，歌將結束的最後一次仍優先。 | 不是 The Balance 的固定 GCD／雙插順序，未模擬倒數、藥水、首個團輔是否落在兩層 DoT 之後、團隊敵人切換或特定 Boss 斷檔。 |
| **重複爆發** | Minuet→Ballad／Ballad→Paeon 在下一首可用時於本歌 ≤3 秒換；Paeon→Minuet ≤12 秒換，不提早改唱備援歌。Apex Arrow 在滿靈魂吟唱或爆發中 ≥80 可用。本版新增 Lv86+、已啟用 Blast Arrow 的 Ballad 中段：剩 18–22 秒且 ≥80、沒有已就緒／25 秒內到來的 Battle Voice 時可先用 Apex；Blast 仍必須有自身預備且原生替換。此為把 The Balance 中段門檻與 RSR 的 Ballad 區間轉成保守規則，不預測下次詩心。 | 兩輪中段實際靈魂吟唱、提前轉歌、刷新與隊伍團輔重疊全部待木樁或團本錄影。無探測他人團輔或自動對齊 Boss 階段。 |
| **單體** | 強力射擊／爆裂射擊、直線射擊／輝煌箭，自己的兩種 DoT 缺一補一，兩種仍在時可用 Iron Jaws；讀到低血量時略過新 DoT（血量門檻只是啟發式，不是實際剩餘壽命）。Empyreal Arrow 不被非滿共享充能擠到後面，Ballad 滿充能可先留出位置。 | DoT 對團輔快照、剩餘壽命不明時的判定、低血量 Boss 最後一輪仍要實測。 |
| **AoE** | 群體設定優先 Wide Volley／Shadowbite、Quick Nock／Ladonsbite、Rain of Death；沿用技能列、技能開關、面向與原生就緒，AoE 無法用才單體備援；Apex/Blast 和兩個高等級觸發保留。 | 現有群體模式有玩家設定和目標幾何限制，沒有逐群最佳命中數或自動多目標 DoT 排程。 |
| **等級同步** | 已核對 Lv25 廣域群射→72 影噬箭、Lv52 小步舞曲、Lv80 絕峰箭、Lv86 爆破箭，Lv90 最終樂章、Lv96 共鳴箭、Lv100 返場的條件。修正 Lv30–39 只有 Mage’s Ballad、或僅開一首歌的設定：上一首已結束且自己原生就緒，可以重唱；不許在歌還在時重唱。Lv85 以下不啟用新增的中段 Apex 規則。 | 須用實際同步副本驗證職業任務未解鎖、低等級替換和切目標時的狀態延遲。 |

## 舞者（DNC）

| 項目 | Xaiver 已核對與本版變更 | 仍需驗收／差異 |
|---|---|---|
| **Lv100 開場** | The Balance、RSR 與可查 Prome 舞者皆有 Standard Step 預舞→Standard Finish→Technical 的開場。Xaiver 不在戰鬥外施放；已入戰且自身 Standard Finish 缺少時，若 Technical 近窗先用就緒的 Finishing Move 或 Standard Step 補回，無可用技能則不硬等。技巧舞只依遊戲量譜實際舞步、就緒與完成後的可用終結。 | 沒有複製倒數腳本、藥水或舞伴自動指派；逐 GCD 的開場及從手動預舞交接待驗收。 |
| **重複爆發** | 確認 Technical Finish 後才考慮投放 Devilment；即將可用的 Devilment 會暫緩 Tillana。讀自身的 Flourishing Finish、Starfall、Last Dance、Finishing Move、Dance of the Dawn 觸發及必要原生替換；確認舞步、自身狀態與 Esprit 才用；避免 Flourish 覆蓋現有觸發。短 GCD 仍受原生插技預算保護，未新增插槽。 | 待實測兩輪 Technical、模式切換與手動施放後確認；異常延遲、舞伴供給、30 秒技能漂移優化未等效。 |
| **單體** | Cascade／Fountain 確認連段，Reverse Cascade／Fountainfall 依真正的可用觸發；Saber Dance、Dawn 檢查 Esprit；到期近者優先，不因即將爆發而捨棄有限觸發。Fan Dance、III、IV 走原生敵人目標。 | 非爆發保留的 Esprit、單體最佳投放順序、與舞伴實際配合仍待木樁／團本。 |
| **AoE** | Windmill→Bladeshower 依正確連段；Rising Windmill／Bloodshower、Fan Dance II 只在實際範圍／可用時送出，找不到合法群體技能時保留單體備援。已開始的無傷害舞步可跟量譜繼續，終結仍要已驗證的舞步數與敵人命中範圍。 | 不自動走入群怪中央、不為範圍切換目標；命中範圍、敵人短暫離開、標準與技巧舞終結實際命中仍待測。 |
| **等級同步** | Lv30 Fan Dance、Lv50 Fan Dance II、Lv62 Devilment。這版同步低於 62 時，可在合法插技使用現有羽毛，不再無謂保留給還沒習得的 Devilment；Lv62+ 的非爆發保留行為不變。Lv70 技巧舞與 Lv82+ Tillana 走技能開關及原生條件；低等級不假設高階資源技可用。 | 低等級副本的群怪半徑、蓄滿羽毛與長短 GCD 輸入仍需實測。 |

測試落點：[XaiverRangedAutoPolicyTests](../../tests/RotationEngine.SmokeTests/XaiverRangedAutoPolicyTests.cs)、[XaiverRangedRotationTests](../../tests/RotationEngine.SmokeTests/XaiverRangedRotationTests.cs)。案例覆蓋上一首歌已結束／尚未結束、Ballad 時段／Lv／團輔邊界、單體與群體羽毛選擇、有無合法插技及沒有羽毛。
