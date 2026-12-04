# XaiverRotation 0.1.62：騎士、暗黑騎士修正

- 共用：比對遊戲資料後確認，23 筆合法坦克 PvE 變化技能的 `Action.ClassJob` 是 0。舊篩選會直接忽略它們，因此即使循環知道下一步，仍無法取得技能列。只補入列號、名稱、職業分類一致的技能，仍排除 PvP，並保留原生就緒／替換檢查。
- 騎士：修正悔罪三劍、忠義之劍連段後續、榮耀之劍無法載入；同步時核對技能階級。離開近戰範圍不再一律停手，聖靈與悔罪系列走合理射程，近身範圍技仍需目標靠近；群體模式不由單體忠義之劍連段插隊。
- 暗黑騎士：讀取高等級血亂狀態，確認變化後的赤紅譫妄／穿刺可在低於 50 黑血時使用；接續實際血亂連段。補入腐穢大地／腐穢黑暗，並以實際掠影時序安排暗影使者；仍保留高等級的防禦魔力。
- 共用插技：讀到新的公共冷卻後重設插技預算，即使玩家排隊輸入、等動畫鎖結束後才讀到。仍以原生動畫鎖及可用時間為準。
- 另核對戰士與絕槍戰士的變化技能列。國際服的技能施放順序、距離和等級同步行為待實機驗收。

參照：[官方騎士指南](https://na.finalfantasyxiv.com/jobguide/paladin/)、[官方暗黑騎士指南](https://na.finalfantasyxiv.com/jobguide/darkknight/)、[PvE Action 資料表](https://github.com/xivapi/ffxiv-datamining/blob/master/csv/en/Action.csv)、[The Balance](https://www.thebalanceffxiv.com/jobs/tanks/)、[RSR](https://github.com/FFXIV-CombatReborn/RotationSolverReborn)。
