# XaiverRotation 職業循環原始碼

按職能瀏覽：[坦克](Tank) · [近戰](Melee) · [遠程物理](PhysicalRanged) · [遠程魔法](MagicalRanged) · [治療](Healer)。

每個職業資料夾的 `Rotation.cs` 同時收錄 PvE 與 PvP。檔內分成 `PvE` 和 `PvP Offline` 兩區。PvP 區是離線演練的技能、資源、時機及連段規則，**不會在遊戲內施放**。機工士的電量、超荷及爆發規劃也在 MCH 資料夾。

[共用引擎](../XaiverRotationEngine.cs) 依職業 ID 讀取這份已編譯的登錄：PvE 取得遊戲技能名單、起手與職能接線；PvP 取得離線練習規則。遊戲內目標、技能可用性與送招仍由 [PvE 插件接線](../../DalamudPlugin/PvE) 處理；[PvP 離線演練](../PvP) 不會呼叫這條路徑。安裝不需額外放置原始碼或設定檔。

| 職能 | 職業資料夾 | PvE／PvP 規則 |
| --- | --- | --- |
| 坦克 | [騎士（PLD）](Tank/PLD) | [Rotation.cs](Tank/PLD/Rotation.cs) |
| 坦克 | [戰士（WAR）](Tank/WAR) | [Rotation.cs](Tank/WAR/Rotation.cs) |
| 坦克 | [暗黑騎士（DRK）](Tank/DRK) | [Rotation.cs](Tank/DRK/Rotation.cs) |
| 坦克 | [絕槍戰士（GNB）](Tank/GNB) | [Rotation.cs](Tank/GNB/Rotation.cs) |
| 治療 | [白魔道士（WHM）](Healer/WHM) | [Rotation.cs](Healer/WHM/Rotation.cs) |
| 治療 | [學者（SCH）](Healer/SCH) | [Rotation.cs](Healer/SCH/Rotation.cs) |
| 治療 | [占星術師（AST）](Healer/AST) | [Rotation.cs](Healer/AST/Rotation.cs) |
| 治療 | [賢者（SGE）](Healer/SGE) | [Rotation.cs](Healer/SGE/Rotation.cs) |
| 近戰 | [武僧（MNK）](Melee/MNK) | [Rotation.cs](Melee/MNK/Rotation.cs) |
| 近戰 | [龍騎士（DRG）](Melee/DRG) | [Rotation.cs](Melee/DRG/Rotation.cs) |
| 近戰 | [忍者（NIN）](Melee/NIN) | [Rotation.cs](Melee/NIN/Rotation.cs) |
| 近戰 | [武士（SAM）](Melee/SAM) | [Rotation.cs](Melee/SAM/Rotation.cs) |
| 近戰 | [奪魂者（RPR）](Melee/RPR) | [Rotation.cs](Melee/RPR/Rotation.cs) |
| 近戰 | [毒蛇劍士（VPR）](Melee/VPR) | [Rotation.cs](Melee/VPR/Rotation.cs) |
| 遠程物理 | [詩人（BRD）](PhysicalRanged/BRD) | [Rotation.cs](PhysicalRanged/BRD/Rotation.cs) |
| 遠程物理 | [機工士（MCH）](PhysicalRanged/MCH) | [Rotation.cs](PhysicalRanged/MCH/Rotation.cs) |
| 遠程物理 | [舞者（DNC）](PhysicalRanged/DNC) | [Rotation.cs](PhysicalRanged/DNC/Rotation.cs) |
| 遠程魔法 | [黑魔道士（BLM）](MagicalRanged/BLM) | [Rotation.cs](MagicalRanged/BLM/Rotation.cs) |
| 遠程魔法 | [召喚士（SMN）](MagicalRanged/SMN) | [Rotation.cs](MagicalRanged/SMN/Rotation.cs) |
| 遠程魔法 | [赤魔道士（RDM）](MagicalRanged/RDM) | [Rotation.cs](MagicalRanged/RDM/Rotation.cs) |
| 遠程魔法 | [繪靈法師（PCT）](MagicalRanged/PCT) | [Rotation.cs](MagicalRanged/PCT/Rotation.cs) |
