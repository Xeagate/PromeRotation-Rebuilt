# Xaiver 時間軸編輯器

## 同一入口、兩種編輯模式

- **Xaiver 原生起手與提示**：編輯倒數、GCD 槽、每格插技與進戰提示，以 Xaiver 自己的 schemaVersion 1 匯入／匯出。選此模式再按「載入使用範例」，可載入[前三個 GCD 的原生範例](../examples/timeline/xaiver-native-editor-sample.json)。範例預設只顯示提示；如自行輸出執行欄位，遊戲仍須原生驗證與手動預備。
- **錨點時間軸**：在同一畫面選錨點、行為組與節點，支援匯入／匯出相容 PTL。兩種模式各自保留編輯內容，匯入時自動按檔案格式切換。不需要安裝其他編輯器或插件。

## 錨點模式試跑

1. 遊戲內開啟 **Xaiver → 戰鬥時間軸 → 時間軸規劃 → 開啟 Xaiver 時間軸編輯器**。插件會讓預設瀏覽器開啟隨插件附帶的離線編輯頁，不需要 Node、登入或上傳文件。開發者也可以從 repo 根目錄執行 `node web/server.mjs`，再開 `http://127.0.0.1:4173/ptl.html`。
2. 選 **載入使用範例**，或從 [讀條同步與技能提示 JSON](../examples/timeline/xaiver-pr-cast-sync.json) 匯入。左欄選錨點，中間管理該錨點的行為組。用「＋ 子節點」構建順序流程，同一層可拖曳，也能使用上下鈕。
3. 範例有 `0 秒 InCombat`、`15 秒 CastStart` 和 `60 秒結束`。給中間錨點的 `Sync.Params.ActionId` 換成該副本的實際讀條技能 ID（`900001` 是教學示意）；用 `WindowBefore=2`、`WindowAfter=3` 接受預估時間前 2 秒至後 3 秒的讀條。例如在 16 秒觀測到讀條，掛在該錨點偏移 1.5 秒的提示就在 17.5 秒出現。
4. 確認右側校驗通過再匯出。回插件點 **匯入 JSON 檔**，脫戰預備，進戰後只以當前選取的敵人讀條同步。此範例只顯示提示，不會代按野火或空氣錨。沒有符合時間窗的讀條，該段就不觸發，不拿其他讀條補位。
5. 要從別檔重用節點：按 **複製節點**，開另一份檔案，選串行／並行節點再點 **貼到目前節點內**。行為組則選目的錨點再按 **貼上行為組**。貼上會重建識別碼，避免跨檔衝突。傳輸欄也能跨視窗手動複製。

## 編輯與播放的差異

- **編輯**：可選 12 種同步、7 種節點，含 15 類有效條件、20 類一般動作和 3 類外部規格。大多數有專用欄位；完整 JSON 欄位可補外掛參數、進階設定或保留未知規格。匯入只處理離線資料，不呼叫外掛。從插件開啟時會載入國際服本機技能表；純網頁版預設只帶範例技能，可另行匯入 `{"16498":"空氣錨"}` 或 TimelineEditor 的 ID → `{ "n": "名稱" }` 格式。即使名稱表是其他語言，匹配仍只看 ID。
- **校驗**：第一個功能錨點要啟用並設為 0 秒／InCombat，時間遞增，最後一個必須標為結束。註解／技術錨點不切段；偏移須在 `0 ≤ Offset < 區間秒數`，且在毫秒精度不能四捨五入到下一個錨點。結束錨點不接行為組。
- **Xaiver 播放**：支援 `None`、`InCombat` 與所選敵人以技能 ID 匹配的 `CastStart`，合用串行／並行／等待／延遲、提示和技能 ID 顯示；技能組順序保留，**只顯示，不排入遊戲佇列**。未支援的同步、不等於錨點時間的手動跳時或強制跳轉不會被當成普通讀條。指定的同步窗逾期會略過該段，後面的獨立錨點可繼續。這不是其他插件的執行器，不執行任意 C#、Lua、指令、傳送或 IPC；不把讀條猜成技能判定。
- **起手另用 Xaiver 原生格式**：[機工士分段起手範例](../examples/timeline/xaiver-mch-level100-sectioned-opener.json) 與 [起手手冊](XAIVER_TIMELINE_OPENER_ZH_TW.md) 示範倒數、GCD 槽與兩個插技。研究時間軸的 PTL 與 Xaiver 原生起手不共用執行欄位，不要在 PTL 的技能組填了技能就以為會自動施放。


## 匯入不上時

- 啟用中的 CastStart 錨點必須填有效技能 ID；多個 ID 可用半形直線分隔。不能用技能名稱或任意正規表示式代替。技術與註解標記不觸發同步。
- 延遲欄不能留空；不需要等待就填 0 毫秒。不想使用節點請停用它。
- 純提示檔可省略 opener，也可留空陣列。若啟用自動起手，至少要有一格 GCD、職業 ID，並通過遊戲內的技能前置檢查。
- Windows 專案捷徑會直接開啟完整編輯器。v0.1.99.0 起，以上情形會用同一組 JSON 樣本在網頁校驗與遊戲匯入器各自測試。

參照 [TimelineEditor 的 PTL 格式](https://github.com/ShoOtaku/TimelineEditor/blob/f425e2081762a41b7a88e53550b4b5db59b78fea/timeline-editor/src/shared/prTypes.ts)、[校驗規則](https://github.com/ShoOtaku/TimelineEditor/blob/f425e2081762a41b7a88e53550b4b5db59b78fea/timeline-editor/src/renderer/pr/prModel.ts)與[同步語意](https://github.com/ShoOtaku/TimelineEditor/blob/f425e2081762a41b7a88e53550b4b5db59b78fea/timeline-editor/src/renderer/pr/sim/simEngine.ts)。介面、校驗和匯入器為 Xaiver 自行實作。
