# XaiverRotation 職業循環原始碼

每個職業資料夾都有 `PvE.cs` 和 `PvP.cs`。PvE 放職業決策；PvP 放離線演練的技能、資源、時機及連段規則，**不會在遊戲內施放**。機工士的電量、超荷及爆發規劃也在 MCH 資料夾。

遊戲內的目標、技能可用性及送招判斷仍在 [PvE 插件接線](../../DalamudPlugin/PvE)；[共用 PvE 決策](../PvE) 和 [PvP 離線模擬器](../PvP) 各自獨立。

| 職能 | 職業資料夾 | PvE | PvP 離線 |
| --- | --- | --- | --- |
| 坦克 | [騎士（PLD）](PLD) | [PvE](PLD/PvE.cs) | [PvP](PLD/PvP.cs) |
| 坦克 | [戰士（WAR）](WAR) | [PvE](WAR/PvE.cs) | [PvP](WAR/PvP.cs) |
| 坦克 | [暗黑騎士（DRK）](DRK) | [PvE](DRK/PvE.cs) | [PvP](DRK/PvP.cs) |
| 坦克 | [絕槍戰士（GNB）](GNB) | [PvE](GNB/PvE.cs) | [PvP](GNB/PvP.cs) |
| 治療 | [白魔道士（WHM）](WHM) | [PvE](WHM/PvE.cs) | [PvP](WHM/PvP.cs) |
| 治療 | [學者（SCH）](SCH) | [PvE](SCH/PvE.cs) | [PvP](SCH/PvP.cs) |
| 治療 | [占星術師（AST）](AST) | [PvE](AST/PvE.cs) | [PvP](AST/PvP.cs) |
| 治療 | [賢者（SGE）](SGE) | [PvE](SGE/PvE.cs) | [PvP](SGE/PvP.cs) |
| 近戰 | [武僧（MNK）](MNK) | [PvE](MNK/PvE.cs) | [PvP](MNK/PvP.cs) |
| 近戰 | [龍騎士（DRG）](DRG) | [PvE](DRG/PvE.cs) | [PvP](DRG/PvP.cs) |
| 近戰 | [忍者（NIN）](NIN) | [PvE](NIN/PvE.cs) | [PvP](NIN/PvP.cs) |
| 近戰 | [武士（SAM）](SAM) | [PvE](SAM/PvE.cs) | [PvP](SAM/PvP.cs) |
| 近戰 | [奪魂者（RPR）](RPR) | [PvE](RPR/PvE.cs) | [PvP](RPR/PvP.cs) |
| 近戰 | [毒蛇劍士（VPR）](VPR) | [PvE](VPR/PvE.cs) | [PvP](VPR/PvP.cs) |
| 遠程物理 | [詩人（BRD）](BRD) | [PvE](BRD/PvE.cs) | [PvP](BRD/PvP.cs) |
| 遠程物理 | [機工士（MCH）](MCH) | [PvE](MCH/PvE.cs) | [PvP](MCH/PvP.cs) |
| 遠程物理 | [舞者（DNC）](DNC) | [PvE](DNC/PvE.cs) | [PvP](DNC/PvP.cs) |
| 遠程魔法 | [黑魔道士（BLM）](BLM) | [PvE](BLM/PvE.cs) | [PvP](BLM/PvP.cs) |
| 遠程魔法 | [召喚士（SMN）](SMN) | [PvE](SMN/PvE.cs) | [PvP](SMN/PvP.cs) |
| 遠程魔法 | [赤魔道士（RDM）](RDM) | [PvE](RDM/PvE.cs) | [PvP](RDM/PvP.cs) |
| 遠程魔法 | [繪靈法師（PCT）](PCT) | [PvE](PCT/PvE.cs) | [PvP](PCT/PvP.cs) |
