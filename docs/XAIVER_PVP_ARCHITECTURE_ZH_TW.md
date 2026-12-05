# Xaiver PvP 離線架構與驗收

Xaiver 沒有 PvP 實戰執行器。共用引擎依職業資料夾內的 `Rotation.cs` 取得對應規則，PvP 則另外建立純離線演練狀態。兩種模式不共用角色狀態，也不互相降級替代。

- [職業索引](../src/RotationEngine/Jobs)：21 個職業各自維護 PvE 與 PvP 區塊。
- [職業資料目錄](../src/RotationEngine/PvP/XaiverPvpCatalog.cs)：遊戲內只讀參考使用已知技能資料，不提交施放。
- [離線演練](../src/RotationEngine/PvP/XaiverPvpPractice.cs)：模擬 GCD、技能組合、資源、冷卻與狀態窗口。分數、時間和演練狀態不是遊戲原生數值。
- [原生 PvE 入口](../src/DalamudPlugin/PvE/CombatAutoRotation.cs)：遇到 PvP 狀態會拒絕啟動。沒有以改名或輸入模擬繞過這道限制。

## 驗收

`dotnet run --project tests/RotationEngine.SmokeTests` 檢查 21 個職業的專項行為與 84 組離線情境；每組重跑兩次。另驗證職業登錄、模式隔離、連段期限、冷卻與防禦規則。測試不連線、不選取玩家、不宣稱是國際服 PvP 實測。參見[離線驗證紀錄](PVP_OFFLINE_VERIFICATION_ZH_TW.md)。
