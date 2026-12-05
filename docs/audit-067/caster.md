# 法系 4 職：技能觀念與實際送出路徑

[上次逐階段逐來源清單](../audit-066/caster.md)保留了每職的官方、The Balance、外部循環參考 原始碼與 外部資料 登錄方案連結。下列重新核對本版 [CasterAutoRotation](../../src/DalamudPlugin/PvE/CasterAutoRotation.cs) 與 [回歸](../../tests/RotationEngine.SmokeTests/XaiverCasterLivePolicyTests.cs)。**The Balance 是循環優先順序與資源取捨的主參照**；外部循環參考、外部資料 的實際執行優先順序、資源管理和回退另外比較。使用官方說明解決等級、資源和原生狀態的版本衝突。

| 職業 | The Balance 主要觀念與保留理由 | 外部循環參考／外部 實作差異 | 觸發 → 原生動作 → 備援／限制 |
| --- | --- | --- | --- |
| 黑魔 BLM | [開場](https://www.thebalanceffxiv.com/jobs/casters/black-mage/openers/)以能完成的火期和魔泉交接來保耀星；[FFXIV 黑魔基本指南](https://www.thebalanceffxiv.com/jobs/casters/black-mage/basic-guide/)的冰期是回魔／冰心準備，不是有一點魔就立刻轉火。低魔時過早消耗資源會少一發火 IV，甚至少一發耀星。 | 外部循環參考 Paradox／Flare Star 預算比較不同魔力分支；登錄方案中的 外部職業參考 黑魔只有資料，未找到可實證相同的循環程式。 | 開場不代預讀；火期看魂、魔力和冰心決定悖論、火 IV、絕望／耀星及魔泉。冰期先確認回魔和造心條件。單體保人身上的雷狀態與自身同目標雷 DoT；AoE 用合法 Freeze／Flare 族；同步 Lv4–34 用 Transpose、Lv70–79 可用 Foul。魔泉後精確兩輪 GCD 待實機。 |
| 召喚 SMN | [召喚指南](https://www.thebalanceffxiv.com/jobs/casters/summoner/basic-guide/)優先確保 Demi 不延誤，元素數量不是理由去壓縮下一次 Demi；能在不損失次數時才保留能量汲取資源到團輔。 | 外部循環參考 Demi 與元素選擇；外部職業參考 FRU 開場包含副本特化，不整套套到木樁。 | 確認現有召喚計時與原生 Demi 替換；單體和 AoE 同時檢查低階／升級根，未變化的 Ruin 不被當作 Demi。已開始的 Crimson Strike 可續接，前置位移仍手動。同步 Lv58 Trance 自身，召喚類 Demi 對敵方；團輔條件不明時不無限保留兩層能量。 |
| 赤魔 RDM | [赤魔指南](https://www.thebalanceffxiv.com/jobs/casters/red-mage/basic-guide/)用短詠唱建立雙重詠唱，給長魔法；近戰連段花的是黑白雙資源，別讓一色溢出或提前打斷連段。 | 外部循環參考 火／聖終結選擇按相對魔元與已持有觸發；外部職業參考 RDM 解析器有爆發技與後續，但開場字典空白。 | 沒能完成一套的魔元前不把微小可用量當成整套；雙詠／加速檢查實際讀條為零。接完已提交單體或近身群體附魔，就三層時再轉核實的魔法終結；群體被停用時回合法單體。保留同步 20/35/50 的階段門檻。 |
| 繪靈 PCT | [繪靈開場](https://www.thebalanceffxiv.com/jobs/casters/pictomancer/openers/)的早開／晚開星空取決於團輔，不是一個固定秒數；優先把有限的加速層用在能完成的墨色，不為了消耗層數而犧牲將過期的錘技或已就緒終結。 | 外部循環參考 的畫布／團輔分支；外部職業參考 的兩種起手與繪圖解析條件不同，非固定 2／3 GCD。 | 原生有畫布且 Starry Muse 替換可用才於本人位置施放；Rainbow Bright 必須實際出現且 Rainbow Drip 原生瞬發。基礎／減色墨色按真實替換和合法讀條。錘技即將到期優先，不強制在團輔中重畫；同步下檢查畫布與上位動作解鎖。 |

沒有開場藥水或預讀腳本；站位與遊戲中的執行順序目前仍待國際服驗收。
