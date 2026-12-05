# XaiverRotation 專用開發參考手冊

> 適用於 [XaiverRotation](../../README.md) 的獨立 Dalamud API 15 插件。本手冊只說明本專案的程式、資料格式、操作與驗收。實際入口以對應提交的原始碼為準。

## 1. 專案範圍

XaiverRotation 內建 21 個標準戰鬥職業的 PvE 循環：4 坦克、4 治療、6 近戰、3 遠程物理、4 遠程魔法。自動與手動為**選敵模式**，不是兩套職業循環：手動跟隨玩家選取的敵人，自動只在符合條件的已交戰敵人中挑選，不替玩家變更遊戲選取目標。自動循環不主動開怪、不控制移動。練習模式只顯示建議，不送出技能。PvP 職業參考是獨立的唯讀路徑，不接上 PvE 循環或練習模式。

[21 職業清單與循環回歸](../PVE_ROTATION_AUDIT_076.md) · [PvP 職業參考](../PVP_ARCHITECTURE.md)

## 2. 開發環境與目錄

使用 .NET 10 SDK 及 Dalamud API 15 開發參考檔。插件專案為 [XaiverRotation.Dalamud.csproj](../../src/DalamudPlugin/XaiverRotation.Dalamud.csproj)，產出的插件是 `XaiverRotation.dll`。

| 位置 | 責任 |
| --- | --- |
| [src/DalamudPlugin](../../src/DalamudPlugin) | 讀取遊戲狀態、控制會話、原生技能驗證、介面、提交技能。 |
| [src/RotationEngine](../../src/RotationEngine) | 決策規則、充能／狀態／插技、可測試的起手與時間軸。 |
| [tests/RotationEngine.SmokeTests](../../tests/RotationEngine.SmokeTests) | 職業、資源、冷卻、時間軸及生命週期的離線回歸。 |
| [tests/distribution](../../tests/distribution) | 發布檔案與執行路徑的回歸檢查。 |
| [web](../../web) | 本機時間軸編輯器。 |

<a name="xaiver-rotation"></a>

## 3. 職業循環與 GCD／oGCD

`Plugin.OnFrameworkUpdate` 更新戰鬥與時間軸，再由 `CombatAutoRotation` 管理 PvE 會話。它依職業派送至坦克、治療、近戰、遠程物理及法系執行器；機工士有專用執行器，但不另成一套專案。選敵、職業規則與送出技能要分離：

1. **讀狀態**：記錄目前職業、等級同步、角色、區域、有效目標、量譜、連段狀態以及技能開關。已提交的動作不是已生效的 Buff；需要觀測時要等客戶端狀態確認。
2. **選候選**：分開單體／範圍、GCD／oGCD。優先處理已開始的連段、即將過期的已確認變招、資源溢出及爆發窗口。缺資料時走保守回退或等候，不猜技能列號。
3. **驗證與送出**：核對原生變招、技能等級、冷卻、充能、目標、距離和動畫鎖。一般插技最多兩次，短 GCD 依職業規則限為單插；不能因為排到高優先度就跳過原生就緒。原生不接受的技能不列入戰鬥紀錄。
4. **診斷**：區分「建議」、「客戶端已接受」和「實際命中」。技能 HUD／紀錄不會證明伺服器命中。

新規則優先寫成純決策，接收明確數值，回傳候選或原因，不直接讀取遊戲物件。可先用 [Xaiver 職業 JSON 格式](../XAIVER_PROFILE_FORMAT.md) 建立離線情境；離線 JSON 不會替換遊戲中的職能執行器。

<a name="xaiver-controls"></a>

## 4. 指令與介面

`/xaiver` 開啟主視窗；`/xaiver toggle` 切換循環，`/xaiver start` 與 `/xaiver stop` 可供快捷列巨集使用。`/xaiver control` 開啟小型控制，`/xaiver float` 切換懸浮窗，`/xaiver hud` 只切換技能 HUD，`/xaiver timeline` 開啟時間軸，`/xaiver hotkeys` 開啟巨集頁。角色或環境不符時由會話檢查阻擋；不要從畫 UI 的函式送技能。

技能開關按職業儲存，不影響玩家手動施放。介面使用繁體中文；升級時須保留既有指令和設定鍵。

「設定 → 顯示」的霧面與半透明外觀由 Xaiver 自行用 ImGui 繪製。半透明效果來自底色、邊框與高光的疊層，不擷取遊戲畫面，也沒有即時折射。安裝包不內附其他插件的元件、渲染器、著色器或素材；遊戲內仍須由 Dalamud API 15 載入，Dalamud 不包含在安裝 ZIP。

「設定 → 顯示」的底色濃度將 0–100 映射至有可讀性下限的半透明程度，不是把面板完全隱藏。明暗比較是介面內建樣本，不讀取遊戲畫面。調整半透明外觀時保留深淺配色、浮窗位置與使用者控制；跨場景的最終可讀性須實機確認。

<a name="xaiver-opener"></a>

## 5. 起手與戰鬥生命週期

`XaiverCombatTimeline` 掌握觀測到的進戰邊緣；`XaiverInCombatOpener` 定義內建序列。以機工士為例，滿等單體可按空氣錨、鑽頭、迴轉飛鋸、掘進機的條件路徑執行；已有符合條件的空氣錨狀態時可從鑽頭開始。只有進戰後前 5 秒內可進入流程，每場一次。切換目標不把未完成的序列帶過去；若原生無法進行，須有短等候上限或回到一般循環。起手獨立於電量、熱量、機器人與野火的即時判定，不是固定秒數照表送技能。這個內建工具序列目前只屬於機工士，非其他職業的行為承諾。

新增起手時，至少測試：準時進入、太晚啟動、失敗後回退、同場切換模式重啟、切敵和退戰後重新開始；不加入預拉或倒數排招。

<a name="xaiver-timeline"></a>

## 6. Xaiver 時間軸

資料解析、遊戲觀測與播放分離。技能提示不會自動施放；白名單職業設定由使用者另外勾選，例如詩人歌長僅套用當場，離開戰鬥後還原。

以下是可直接匯入的 **Xaiver 編輯器 v1 JSON**：進戰 5 秒顯示文字提醒。

```json
{
  "schemaVersion": 1,
  "title": "Xaiver 測試軸",
  "durationSeconds": 10,
  "events": [
    {
      "id": "check-5",
      "name": "觀察第 5 秒的狀態",
      "startSeconds": 5,
      "durationSeconds": 1,
      "category": "manual"
    }
  ]
}
```

在「時間軸規劃」匯入檔案或貼上明文 JSON，在脫戰時預備下一場，進入 PvE 戰鬥後才開始。事件必須在時間軸的長度內；時間從實際觀測到的進戰起算，不是倒數。開發新節點時，在 `XaiverTimelineJobNodes` 加入型別、職業與驗證規則，禁止未知欄位被當成可執行指令。遊戲讀條同步只觀察目前選取的敵人；死亡、換職／換區等環境變更皆應停止，不補播很久以前的提示。

<a name="xaiver-verification"></a>

## 7. 測試、打包與驗收

```text
dotnet run --project tests/RotationEngine.SmokeTests
python -m unittest discover -s tests/distribution
node --test web/tests/*.test.mjs
dotnet build src/DalamudPlugin/XaiverRotation.Dalamud.csproj -c Release
```

Windows 可執行 [scripts/verify.ps1](../../scripts/verify.ps1)。循環變更要有單體、範圍、不同同步等級、沒有目標、資源上限、變招及爆發測試；時間軸則要測有效時刻、超界、未支援節點、停止和清除狀態。CI 通過且版本遞增才更新安裝來源；發布時核對提交、API 15、ZIP、雜湊和 `repo.json`。只改文件不發新安裝包。**國際服實際出招、延遲、團輔對齊及副本轉場另行驗收，不用 CI 結果代替。**

安裝方式與發布驗收流程請見[安裝及建置指南](../DALAMUD_PLUGIN.md)。
