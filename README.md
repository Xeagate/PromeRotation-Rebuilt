# XaiverRotation

《Final Fantasy XIV》的繁體中文 Dalamud API 15 插件。包含 21 個標準戰鬥職業的 PvE 循環預覽、技能開關、戰鬥控制面板，以及可離線使用的測試與時間軸工具。限職與 PvP 不在支援範圍內；國際服遊戲內驗收尚未完成。

## 遊戲內安裝與更新

**把這個網址貼到 Dalamud 的自訂插件來源：**

```text
https://raw.githubusercontent.com/Xeagate/XaiverRotation/plugin-dist/repo.json
```

1. 在遊戲內輸入 `/xlsettings`，進入「實驗性」的「自訂插件來源」，新增上面的網址後儲存。
2. 輸入 `/xlplugins`，搜尋 **XaiverRotation** 並安裝。
3. 之後從同一個畫面更新即可，不需要重複添加來源或手動覆蓋 ZIP。

[插件來源 JSON](https://raw.githubusercontent.com/Xeagate/XaiverRotation/plugin-dist/repo.json) · [目前發布版本與 CI 紀錄](https://github.com/Xeagate/XaiverRotation/blob/plugin-dist/latest.json) · [安裝與建置說明](docs/DALAMUD_PLUGIN.md)

## 基本操作

- `/xaiver`：開啟主介面。選好 PvE 敵對目標，再使用 `/xaiver toggle` 手動啟停循環。
- **遊戲狀態**：以卡片查看角色、目標、技能、狀態列表和隊伍血量。
- **職業預設**：依職能點選職業圖示，獨立設定 PvE 循環與單體／群怪。PvP 不支援。
- **職業與循環**：選擇職業，機工士也在同一份清單中，選取後可設定野火、過熱與群怪的離線模擬。
- **技能**：選職業後，點選圖示可逐項控制是否允許自動施放，不影響手動操作。更改目前職業時，循環會先停止。
- `/xaiver control`：開啟小型控制，分為「基本」、「技能」、「資源」和「判定」。
- `/xaiver hotkeys`：開啟快捷列巨集頁。上方有獨立的「啟動循環」與「停止循環」；下方的「複製」按鈕不會執行指令。
- `/xaiver float`：開關戰鬥懸浮窗；展開可選「自動／手動／關閉」，縮小只保留標題與展開／關閉按鈕。
- `/xaiver hud`：顯示技能 HUD，不會單獨啟動循環。
- `/xaiver timeline`：開啟遊戲內時間軸，保留戰鬥紀錄並可載入 [Prome／Xaiver 規劃](docs/PROME_TIMELINE_RUNTIME.md)，進戰後顯示提醒。
- **設定 → 通用**：可開啟「練習模式：只提示、不代打」，也可單獨切換近戰真北。練習模式的建議會出現在技能 HUD。
- **設定 → 詩人歌軸**：可分別設定三首歌換歌前預計唱多久。
- **設定 → 顯示**：切換原版、日間、夜間與整體配色；預設使用實色背景，也可開啟半透明背景。「液態玻璃」與主題配色可分開切換，所有配色都能使用原生玻璃材質。以「流光」搭配「主題原色」可還原原版 Liquid 效果。

[21 職業與 RSR／PromeRotation 程式碼對照及實測清單](docs/audit-070/README.md) · [v0.1.71 循環穩定性與驗收清單](docs/PVE_ROTATION_STABILITY_071.md)

## 離線工具與開發

- **機工士決策實驗室**：在 Windows 執行 [start-mch-testbench.cmd](scripts/start-mch-testbench.cmd)，或執行 `dotnet run --project tools/MchTestBench`。支援單體、群怪、過熱與自訂測試情境。
- **本機時間軸編輯器**：執行 [start-timeline.cmd](scripts/start-timeline.cmd)，或執行 `node web/server.mjs` 後開啟 [本機編輯器](http://127.0.0.1:4173)。
- **建置與回歸**：使用 .NET 10 SDK，並依[插件建置說明](docs/DALAMUD_PLUGIN.md)準備 Dalamud API 15。Windows 可執行 `.\scripts\verify.ps1`。
- **PromeRotation 參考**：[繁中開發手冊](docs/reference/PROMEROTATION_1_5_1_8_ZH_TW.md) · [Xaiver 整合與匯入指南](docs/PROMEROTATION_INTEGRATION_ZH_TW.md)。
- **開發文件**：[架構](docs/ARCHITECTURE.md)、[職業規則 JSON 格式](docs/XAIVER_PROFILE_FORMAT.md)、[路線圖](docs/ROADMAP.md)、[專案驗證紀錄](https://github.com/Xeagate/XaiverRotation/actions)。

本專案不是 Square Enix 或其他插件作者的官方作品。CI 通過代表建置和離線回歸通過，不代表國際服實測完成。專案原創程式碼採 MIT 授權；第三方素材與依賴仍依各自授權。
