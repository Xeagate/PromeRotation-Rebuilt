# Xaiver PvP 遠程物理離線巡檢

| 職業 | Xaiver 規則 | 專項 |
| --- | --- | --- |
| 機工士 | [MCH](../src/RotationEngine/Jobs/PhysicalRanged/MCH/Rotation.cs) | 分析、過熱、野火及烈焰彈的連接與到期 |
| 詩人 | [BRD](../src/RotationEngine/Jobs/PhysicalRanged/BRD/Rotation.cs) | 起手可用性、後續狀態及施放時機 |
| 舞者 | [DNC](../src/RotationEngine/Jobs/PhysicalRanged/DNC/Rotation.cs) | 舞步／終結技窗口與防守切換 |

檢查 [Xaiver 離線模型](../src/RotationEngine/PvP/XaiverPvpPractice.cs) 的候選、理由和狀態變化，不推斷遊戲內傷害或冷卻數值。不改 PvE、不同步原生戰鬥狀態、不向遊戲送出技能。完整測試請看[離線驗證紀錄](PVP_OFFLINE_VERIFICATION_ZH_TW.md)。
