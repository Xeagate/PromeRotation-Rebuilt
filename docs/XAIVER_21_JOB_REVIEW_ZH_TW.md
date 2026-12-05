# Xaiver 21 職 PvE 巡檢

這份清單只描述 Xaiver 的職業規則與驗證。原先的外部比較保留在本專案 Git 歷史中，不是運行、編譯或安裝的依賴。國際服的等級與技能變化以官方職業指南和遊戲原生資料核對；PvP 離線演練不替代 PvE 回歸。

| 職業 | Xaiver 循環規則 | 核對重點 |
| --- | --- | --- |
| 騎士 PLD | [PLD/Rotation.cs](../src/RotationEngine/Jobs/Tank/PLD/Rotation.cs) | 安魂階段與普通連段是分開的 GCD 決策；保留 Xaiver 自身的聖靈、聖環及術式可用條件。 |
| 戰士 WAR | [WAR/Rotation.cs](../src/RotationEngine/Jobs/Tank/WAR/Rotation.cs) | 原初解放、戰嚎和崩裂分開判斷；核對消耗門檻及單體／範圍分支，不套高難起手。 |
| 暗黑騎士 DRK | [DRK/Rotation.cs](../src/RotationEngine/Jobs/Tank/DRK/Rotation.cs) | 先處理暗影鋒溢出，再排爆發技能；保留 Xaiver 的 MP 底線、血量譜及範圍判斷。 |
| 絕槍戰士 GNB | [GNB/Rotation.cs](../src/RotationEngine/Jobs/Tank/GNB/Rotation.cs) | 核對烈牙、續劍與獅心路徑。保留 Xaiver 的彈藥與變招條件，不起用固定簡易起手。 |
| 白魔道士 WHM | [WHM/Rotation.cs](../src/RotationEngine/Jobs/Healer/WHM/Rotation.cs) | 參考神速、法令、持續傷害和填充的排程；不能拿高難輸出優先序取代 Xaiver 的保命判定。 |
| 學者 SCH | [SCH/Rotation.cs](../src/RotationEngine/Jobs/Healer/SCH/Rotation.cs) | 連環計、以太超流、能量吸收分開；保留 Xaiver 緊急治療與結餘資源的優先權。 |
| 占星術師 AST | [AST/Rotation.cs](../src/RotationEngine/Jobs/Healer/AST/Rotation.cs) | 光速、占卜、發卡和抽卡獨立判斷；卡片及治療仍依 Xaiver 的可用性與隊伍狀況。 |
| 賢者 SGE | [SGE/Rotation.cs](../src/RotationEngine/Jobs/Healer/SGE/Rotation.cs) | 區分心神風息、均衡和攻擊；保留 Xaiver 的盾、蛇膽及毒蛇刺判定，不套用固定預鋪。 |
| 武僧 MNK | [MNK/Rotation.cs](../src/RotationEngine/Jobs/Melee/MNK/Rotation.cs) | 震腳、必殺技及鬥氣分開；保留 Xaiver 的實際變招與量譜狀態，不照抄特定等級同步方案。 |
| 龍騎士 DRG | [DRG/Rotation.cs](../src/RotationEngine/Jobs/Melee/DRG/Rotation.cs) | 比對戰鬥連禱、高跳後續及龍血技能；保留 Xaiver 的後續變招防擠壓和位移選項。 |
| 忍者 NIN | [NIN/Rotation.cs](../src/RotationEngine/Jobs/Melee/NIN/Rotation.cs) | 介毒、攻其百雷、天地人和生殺有各自條件。不以註冊順序取代 Xaiver 的 60／120 秒與已就緒忍術判定。 |
| 武士 SAM | [SAM/Rotation.cs](../src/RotationEngine/Jobs/Melee/SAM/Rotation.cs) | 參考奧義、殘心、劍氣及明鏡分工；居合仍依 Xaiver 的真實技能形態及劍閃。 |
| 奪魂者 RPR | [RPR/Rotation.cs](../src/RotationEngine/Jobs/Melee/RPR/Rotation.cs) | 核對附體連擊、資源與投影程式。核對附體優先和收尾，PvP 仍與 PvE 相互獨立。 |
| 毒蛇劍士 VPR | [VPR/Rotation.cs](../src/RotationEngine/Jobs/Melee/VPR/Rotation.cs) | 雙牙、蛇尾與祖靈變招有獨立求解；保留 Xaiver 依實際狀態和變更後技能銜接，不盲換等級同步起手。 |
| 詩人 BRD | [BRD/Rotation.cs](../src/RotationEngine/Jobs/PhysicalRanged/BRD/Rotation.cs) | 核對 [國際服指南](https://na.finalfantasyxiv.com/jobguide/bard/)；Xaiver 回歸保留九天連箭優先、碎心箭充能及歌曲可調，並驗證單體／範圍分支。 |
| 機工士 MCH | [MCH/Rotation.cs](../src/RotationEngine/Jobs/PhysicalRanged/MCH/Rotation.cs) | 比對熱量保護與電量共用時序；v0.1.96.0 已落地「新超荷不能擠掉可救的掘地飛輪」，保留 100 電與既有溢出規則。 |
| 舞者 DNC | [DNC/Rotation.cs](../src/RotationEngine/Jobs/PhysicalRanged/DNC/Rotation.cs) | 結束舞步、進行中舞步及扇舞分層；保留 Xaiver 正在跳舞時優先完成與資源判斷。 |
| 黑魔道士 BLM | [BLM/Rotation.cs](../src/RotationEngine/Jobs/MagicalRanged/BLM/Rotation.cs) | 核對 [國際服指南](https://na.finalfantasyxiv.com/jobguide/blackmage/)；檢查 Xaiver 火／冰、悖論與通曉分支。沒有拿 PvP 的 Fire III／IV 演練當 PvE 驗證。 |
| 召喚師 SMN | [SMN/Rotation.cs](../src/RotationEngine/Jobs/MagicalRanged/SMN/Rotation.cs) | 灼熱之光、召喚後能力與以太超流分開；保留 Xaiver 實際召喚獸、神召喚狀態及移動條件。 |
| 赤魔道士 RDM | [RDM/Rotation.cs](../src/RotationEngine/Jobs/MagicalRanged/RDM/Rotation.cs) | 比對魔法劍後決斷／焦熱優先於填充；保留 Xaiver 的雙色魔元與依變招接續。 |
| 繪靈法師 PCT | [PCT/Rotation.cs](../src/RotationEngine/Jobs/MagicalRanged/PCT/Rotation.cs) | 參考彩繪、構想、減色和錘子期限分工；保留 Xaiver 的變招查證與可讀條條件。 |

## 可重現驗證


`dotnet run --project tests/RotationEngine.SmokeTests` 包含 21 職各 10 個 PvE 模擬條件（單體、範圍、空資源、滿資源、僅 GCD、僅 oGCD、全鎖、脫戰、技能未就緒、無敵對目標），共 210 組、逐組兩次。僅 GCD 時不能回傳 oGCD，僅 oGCD 時不能回傳 GCD；無目標不一律禁止治療或自保。用不同的 PvP 路由另跑 84 組／168 次。這些是決策驗證，不代表已驗收各職國際服載入、每個職業起手、實際傷害或木人測試。

## 國際服驗收順序

1. 在 `/xlplugins` 核對所裝版本是否與 [更新紀錄](https://github.com/Xeagate/XaiverRotation/blob/plugin-dist/latest.json)一致。
2. 機工士優先：選中木人、進入戰鬥並確認第一個技能。測到 90 電且下一招加 20 電時，核對是否在加電前派出機器人。若沒有，記錄版本、電量、技能名稱，以及「自動與目標 → 判定 → 不出招診斷」的訊息。
3. 其餘職業各確認進入戰鬥後的第一招、後續連段或變招及技能名稱；再確認單人復活接續、團滅重置、退戰及換區不會誤啟動。記錄客戶端語言與職業，不以離線成功代替實機結果。
