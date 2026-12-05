# RSR 7.5.8.15 相容性對照

GitHub 的 [正式發布](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/releases/tag/7.5.8.15)及 [公開插件清單](https://github.com/FFXIV-CombatReborn/CombatRebornRepo/blob/main/pluginmaster.json)在 2026-12-05 顯示 7.5.8.15 為正式版本，使用 Dalamud API 15。Windows 資料夾名稱 7.5.1.21 對應較早的公開發布，未據此推斷安裝檔內容。

按 [7.5.8.14 → 7.5.8.15 比較](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/compare/7.5.8.14...7.5.8.15)，這次上游更新是指令清理修正及套件版本更新，沒有新的職業循環修改。Xaiver 有同類風險：若 /xaiver 註冊失敗，舊版卸載仍會嘗試移除它。新版只移除自己成功註冊且目前仍歸自己所有的處理器；已卸載或已由別人替換時不移除。既有 /xaiver toggle、/xaiver timeline、快捷列與設定保持不變。若遇到重複註冊，仍能透過插件清單開啟介面。

沒有匯入 RSR 程式碼、DLL 或相依套件。驗證情境包含註冊失敗、換成其他處理器、沒有活動指令、正常註冊後清理及重複清理。國際服實機重載仍待驗收。
