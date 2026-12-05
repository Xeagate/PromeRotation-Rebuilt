# XaiverRotation 職業循環原始碼

每個職業資料夾的 `Rotation.cs` 同時收錄 PvE 與 PvP。檔內分成 `PvE` 和 `PvP Offline` 兩區。PvP 區是離線演練的技能、資源、時機及連段規則，**不會在遊戲內施放**。機工士的電量、超荷及爆發規劃也在 MCH 資料夾。

[共用引擎](../XaiverRotationEngine.cs) 依職業 ID 讀取這份已編譯的登錄：PvE 取得遊戲技能名單、起手與職能接線；PvP 取得離線練習規則。遊戲內目標、技能可用性與送招仍由 [PvE 插件接線](../../DalamudPlugin/PvE) 處理；[PvP 離線演練](../PvP) 不會呼叫這條路徑。安裝不需額外放置原始碼或設定檔。

| 職能 | 職業資料夾 | PvE／PvP 規則 |
| --- | --- | --- |
| 坦克 | [騎士（PLD）](PLD) | [Rotation.cs](PLD/Rotation.cs) |
| 坦克 | [戰士（WAR）](WAR) | [Rotation.cs](WAR/Rotation.cs) |
| 坦克 | [暗黑騎士（DRK）](DRK) | [Rotation.cs](DRK/Rotation.cs) |
| 坦克 | [絕槍戰士（GNB）](GNB) | [Rotation.cs](GNB/Rotation.cs) |
| 治療 | [白魔道士（WHM）](WHM) | [Rotation.cs](WHM/Rotation.cs) |
| 治療 | [學者（SCH）](SCH) | [Rotation.cs](SCH/Rotation.cs) |
| 治療 | [占星術師（AST）](AST) | [Rotation.cs](AST/Rotation.cs) |
| 治療 | [賢者（SGE）](SGE) | [Rotation.cs](SGE/Rotation.cs) |
| 近戰 | [武僧（MNK）](MNK) | [Rotation.cs](MNK/Rotation.cs) |
| 近戰 | [龍騎士（DRG）](DRG) | [Rotation.cs](DRG/Rotation.cs) |
| 近戰 | [忍者（NIN）](NIN) | [Rotation.cs](NIN/Rotation.cs) |
| 近戰 | [武士（SAM）](SAM) | [Rotation.cs](SAM/Rotation.cs) |
| 近戰 | [奪魂者（RPR）](RPR) | [Rotation.cs](RPR/Rotation.cs) |
| 近戰 | [毒蛇劍士（VPR）](VPR) | [Rotation.cs](VPR/Rotation.cs) |
| 遠程物理 | [詩人（BRD）](BRD) | [Rotation.cs](BRD/Rotation.cs) |
| 遠程物理 | [機工士（MCH）](MCH) | [Rotation.cs](MCH/Rotation.cs) |
| 遠程物理 | [舞者（DNC）](DNC) | [Rotation.cs](DNC/Rotation.cs) |
| 遠程魔法 | [黑魔道士（BLM）](BLM) | [Rotation.cs](BLM/Rotation.cs) |
| 遠程魔法 | [召喚士（SMN）](SMN) | [Rotation.cs](SMN/Rotation.cs) |
| 遠程魔法 | [赤魔道士（RDM）](RDM) | [Rotation.cs](RDM/Rotation.cs) |
| 遠程魔法 | [繪靈法師（PCT）](PCT) | [Rotation.cs](PCT/Rotation.cs) |
