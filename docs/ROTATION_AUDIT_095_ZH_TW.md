# XaiverRotation 0.1.95.0 回歸與清理

本輪針對可重現的決策與時間邊界，不宣稱把整套國際服 PvP 技能、傷害或所有 PvE 實戰情境移植完成。

## 修正與驗收

| 範圍 | 發現與處理 | 回歸 |
|---|---|---|
| PvP 離線職業模型 | 對照國際服職業指南的 PvP 頁籤，核對 21 職演練中的技能名稱。修正騎士「Imperator → Confiteor」、狩魂者「Grim Swathe → Executioner's Guillotine」、黑魔法師「Fire → Fire III」，避免把其他前置狀態下的技能誤當成直接接技。 | 21 職各自驗證相應接技；起手前不可接、窗口結束後不可接、接完清除狀態。 |
| PvP 機工士模型 | 充能射擊堆三層後觸發模擬過熱，過熱時轉成有獨立冷卻的烈焰彈。建議在有時間接烈焰彈時先放野火，避開分析工具狀態和目標防禦。畫面顯示充能／窗口以及等待原因。 | 新增未過熱、野火插入、獨立冷卻、野火加分及狀態到期案例。原有 84 個情境各重跑兩次，包含新狀態的完整順序及資料。 |
| PvE 機工士 | 電量預測獨立處理 GCD 與機器人準備節點；GCD 恰好到達準備截止時可計入當前窗口，超過就不可計入。120 秒間隔與 16 分鐘上限不變。 | 新增截止當下與剛超過的成對案例；保留 90＋20、熱量、8 個窗口與時軸漂移回歸。 |
| 時間軸 | 切換選取目標後重讀同一段讀條，不再重複送給時間軸。去重以來源、技能 ID 和讀條起點判定，保留不同來源或真正的新一輪讀條。過期輸入不會倒退播放時間。修正 PTL 偏移四捨五入到下一個錨點仍被接受的邊界。 | 同一讀條 600 次重取不耗盡緩衝區；不同敵人與同敵人的新讀條仍會依順序觸發，既有起手、重置及相容匯入回歸保留。 |
| 程式清理 | 移除未接入任一入口的舊決策轉接及機工士草稿。把回歸演練器搬到測試專案，不包入插件。移除職業圖示重複取用與可空參考問題。 | 檢查程式引用、空白錯誤、繁體字串、發行檔案規格與 Windows 組件建置。 |

## 來源與限制

- [RSR 機工士 PvP 決策](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Ranged/Machinist/MCH_Default.PvP.cs)：參考狀態及技能可用性先決條件；沒有匯入程式碼或組件。
- [PromeRotation 公開開發文件](https://github.com/PromeRotation/PromeRotation-Docs/tree/63349994ef854326e3863facfa3bc047877e8a82)：參考起手、優先順序及事件與持續決策分開的做法。現有的 Xaiver 時間軸格式和執行授權不變。
- 國際服官方指南：[騎士](https://na.finalfantasyxiv.com/jobguide/paladin/#pvp)、[狩魂者](https://na.finalfantasyxiv.com/jobguide/reaper/#pvp)、[黑魔法師](https://na.finalfantasyxiv.com/jobguide/blackmage/#pvp)、[機工士](https://na.finalfantasyxiv.com/jobguide/machinist/#pvp)。只參考技能關係；演練分數、回合及狀態長度不是遊戲數值。
- 不修改 PvP 實戰入口，不提交技能，不會把離線模擬算作木人實測。國際服載入、畫面與實際戰鬥仍需驗收。

執行 `dotnet run --project tests/RotationEngine.SmokeTests`、`dotnet run --project tests/Appearance.SmokeTests`、`dotnet run --project docs/examples/RotationAndOpener`、`python3 -m unittest discover -s tests/distribution`、`node --test web/tests/*.test.mjs`。Windows／API 15 結果請以 PR 上對應版本的 GitHub Actions 為準。
