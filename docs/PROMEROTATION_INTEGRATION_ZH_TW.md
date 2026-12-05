# XaiverRotation × PromeRotation 整合指南

- 想查 PR v1.5.1.8 的介面：看[繁體中文參考手冊](reference/PROMEROTATION_1_5_1_8_ZH_TW.md)。
- 想把 PR 時間軸拿到遊戲用：看[遊戲內時間軸與相容範圍](PROME_TIMELINE_RUNTIME.md)。
- 想在 Xaiver 新增職業規則：看[職業設定檔 JSON 格式](XAIVER_PROFILE_FORMAT.md)與[決策架構](XAIVER_ACR_ARCHITECTURE.md)。

**兩者是不同宿主。** XaiverRotation 是獨立的 Dalamud API 15 插件，不需要安裝 PR，不載入 PR 的 ACR DLL，也不等於支援 PR 的國際服 ACR SDK。參考手冊中的 PR 路徑、簽章和排程參數不可直接用在 Xaiver。舊的 [API 15 相容性稽核](PROMEROTATION_API15_COMPATIBILITY.md)是當時的研究紀錄；其中的「唯讀宿主」不描述目前獨立版的 PvE 循環。

## 開發對照

PR 手冊作為 Xaiver 的開發架構參考。新職業與功能依 [Xaiver 開發架構](XAIVER_ACR_ARCHITECTURE.md) 拆分決策、執行、事件、設定與回歸測試；不要直接依賴 PR 的宿主介面。

| PR 參考概念 | Xaiver 目前怎麼做 |
| --- | --- |
| `IRotation`、`IDecisionResolver` 與優先順序 | 先讀取角色、技能與目標狀態，再由職業規則挑候選技能。新增規則時，分開測單體、AoE、冷卻、狀態將過期與等級同步。 |
| GCD／oGCD 的兩條決策路徑 | 使用觀測到的公共冷卻、玩家施法狀態、動畫鎖與原生技能就緒檢查；一般循環最多雙插，短循環依職業規則最多單插。不要移植 PR 的固定秒數當成通用判定。 |
| QT、Hotkey 及職業設定 | 使用 Xaiver 的逐職業技能開關與現有 `/xaiver toggle`。匯入檔不能執行快捷指令、開啟循環或覆寫職業預設。 |
| 起手、事件與偵錯 | 使用現有的 PvE 進戰狀態、技能 HUD 和戰鬥紀錄；機工士另有獨立的命名進戰序列；沒有 PR 的倒數預讀或事件 DLL。紀錄是客戶端接受的技能，不是伺服器命中紀錄。 |
| `IJobNodeProvider` 與節點工廠 | Xaiver 只解析已知的節點與欄位。技能節點只顯示提示；詩人歌長需手動勾選，只對當場有效。任意腳本、移動、瞬移、強制使用技能及外部命令不載入。 |

## 手冊 5.7／5.8 在 Xaiver 的實作

- [5.7 Timeline 節點提供者](reference/PROMEROTATION_1_5_1_8_ZH_TW.md#pr-5-7) → `XaiverTimelineJobNodes`：僅登錄內建、型別明確的節點。支援清單顯示在「時間軸規劃」；解析、驗證與本場覆寫分離。
- [5.8 起手](reference/PROMEROTATION_1_5_1_8_ZH_TW.md#pr-5-8) 與 [5.9 戰鬥事件](reference/PROMEROTATION_1_5_1_8_ZH_TW.md#pr-5-9) → `XaiverInCombatOpener` 與遊戲觀測戰鬥狀態：機工士滿等單體工具序列可在「起手」分頁查看。只有偵測到進戰後 5 秒內、符合既有量譜與冷卻條件，才會進入起手；切敵取消當前序列、同場重開不會重跑，退戰後才讓下一場重新判定。
- 工具步驟仍須客戶端接受才前進。空氣錨已先打且符合量譜和冷卻條件時可從鑽頭開始；不可用時回到普通職業規則。起手分頁不是完整野火清單；機器人、熱量與爆發仍由各自的即時判定負責。其他職業維持既有循環，不套用機工士序列。

## 匯入測試：時間轉換比翻譯名稱更重要

1. 先用[進戰第 5 秒提示的範例](examples/prome-timeline-demo.json)驗證基本流程：在遊戲輸入 `/xaiver timeline`，切到「時間軸規劃」後載入，於脫戰預備，再開始一場 PvE 戰鬥。
2. 保留原始 JSON 欄位（例如 `meta.source`、`Root`、`Anchors`、`Entries`、`manual.timeMs`）與技能 ID。可翻譯的是標題、註解與提示文。一般提示為「進戰後經過」的時間，不是開場倒數。
3. PR WebTimeline 的扁平匯出可能附一個不含延遲的合成 `Root`。匯入器辨識原始及繁中匯出標題後會以 `manual.timeMs` 為準；如果缺少 `manual`，會明確拒絕，不把提示擠到進戰第 0 秒。
4. PTL 的 `Offset` 必須大於等於 0，且小於到下一個有效錨點的間距。讀條同步只看你當前選取的敵人；遇到不支援的條件，檢查匯入警告，不以猜測時間補上。
5. 開發端先跑 `dotnet run --project tests/RotationEngine.SmokeTests`；CI/API 15 編譯與離線重播通過後，再在國際服確認讀條同步和副本轉場。

建議把 PR 相容性問題拆成三項回報：**匯入是否成功、提示秒數是否正確、遊戲內是否驗證**。不要把能讀檔等同於能執行 PR 腳本。
