# 遊戲內時間軸：PromeRotation 相容範圍

[Prome WebTimeline 的讀入與錨點程式碼](https://github.com/PromeRotation/WebTimeline/blob/e854ea01b2928217c2afc1bc72924f0d9ff079f9/public/timeline-import-parser.js)、[Prome ACR 文件的 Timeline 職業節點](https://github.com/PromeRotation/PromeRotation-Docs/blob/63349994ef854326e3863facfa3bc047877e8a82/ACR%20%E6%96%B0%E6%89%8B%E6%95%99%E7%A8%8B%EF%BC%9A%E4%BB%8E%20Rider%20%E5%88%B0%E8%AF%97%E4%BA%BA%E5%AE%9E%E6%88%98.md#10-%E5%8A%A0-timeline-%E8%81%8C%E4%B8%9A%E8%8A%82%E7%82%B9%E8%BF%9B%E9%98%B6)是本次相容介面的參照。不是把 PR 宿主 DLL 裝進 Xaiver，也不聲稱是相同的完整執行引擎。

[PromeRotation 繁中手冊及 Xaiver 開發對照](PROMEROTATION_INTEGRATION_ZH_TW.md)

## 入口

1. 在遊戲輸入 `/xaiver timeline`，選「時間軸規劃」。
2. 選本機 UTF-8 JSON／PTL，或複製明文 JSON 後按「從剪貼簿載入 JSON」。[示範檔](examples/prome-timeline-demo.json)在進戰第 5 秒顯示一條提醒。
3. 核對副本、職業、提示與未支援節點後，在**脫戰**時按「預備下一場戰鬥」。進入 PvE 戰鬥才開始。選取要監聽的敵人以同步其實際讀條。
4. 同視窗另有「起手」分頁，查看機工士內建工具起手與下一步。它與匯入軸相互獨立，沒有預拉；詳見[整合指南](PROMEROTATION_INTEGRATION_ZH_TW.md)。
5. 當場提示顯示於規劃頁及技能 HUD。退戰、死亡、換職／換區或手動停止會清除本場覆寫；下一場須重新預備。原「戰鬥紀錄」仍在同一視窗的另一分頁。

## 確認的行為

| 匯入內容 | Xaiver 行為 |
| --- | --- |
| 傳統 `Meta/Root` | 序列、並行、延遲、啟用開關，等待 `InCombat` 或具體技能 ID 的 `CastStart`，有讀到才繼續。 |
| PTL `Anchors/Entries` | 機制錨點加 Offset，Offset 可為零但必須嚴格小於下一錨點的間距。無效事件列為警告；技術／註解錨點不切段。支援的同步錨點改用實際讀條時刻。 |
| Prome WebTimeline 扁平匯出 | 已知原始與繁中匯出標題使用 `manual.timeMs`，缺少 `manual` 時拒絕，避免誤把提示排在 0 秒。 |
| Xaiver Web 編輯器的 v1 JSON | 以相對進戰秒數提示事件，不改原本編輯器檔案格式。 |
| `ShowHint`、`Action`、`EnqueueSkill` | 顯示提示或技能名稱，**不送出技能**。沒有讀條時不猜時間，也不在卡頓後補發很久以前的提醒。 |
| `bardsongduration` | 進戰前另外勾選允許、且當前職業為詩人時，套用本場歌長。驗證後四捨五入至整秒，不寫入固定歌軸設定。 |

此版本不支援 PR 私有時間軸庫的封裝、完整條件／分支、倒數／預拉、聊天命令、批量 QT 或自動技能佇列。不監看整場所有敵人的封包或實際命中；讀條只取玩家當下選中的敵人。原生 API 15 的建置／離線重播不等於國際服實戰驗收。
