# XaiverRotation 0.1.65：三職業循環追查

## 忍者

- 補上天地人的原生 7403 起手，不再只等玩家手動施放。單體依實際變化讀取風魔手裡劍 → 雷遁 → 水遁；貼近群怪且沒有土遁時可用風魔手裡劍 → 火遁 → 土遁。爆發判斷看玩家自己的攻其不備／苦無相關弱化、等級、技能開關及遊戲就緒。
- 等待天地人狀態和原生替換，過場不輸入一般結印，不重送未確認換位的上一招。100 級在遊戲確認天理人道預備後接續；命水只消耗已有的水遁相關增益，並避免忍氣溢出或吃掉即將使用的爆發前置。
- [官方 7.1 更新說明](https://na.finalfantasyxiv.com/lodestone/topics/detail/9b42b2425f3a680caea3281ccd65c99677cb00e2) 已允許天地人期間移動。因此不加站定條件，仍遵守既有的 PvE 目標、原生範圍及插技限制。

## 蝰蛇劍士

- 按已確認的磨銳狀態及實際毒液選起手和單體／群體終結，不以固定上一個本地動作當成觸發。
- Bite、Thresh 及飛蛇追擊的六種後續分別核對本人的狀態、原始技能是否真的變化成對應技能及原生就緒。飛蛇的雙牙／雙顎不會借用其他系列的觸發。

## 龍騎士

- 以現有目標身上本人的持續傷害和槍氣判斷更新分支，切換目標時不沿用舊目標弱化。雙重連段替換確認後才送出龍牙龍爪／龍尾大迴旋的對應終結。
- 龍劍看真正下一招的原生就緒，不用上一招猜。納斯特隆、幻象衝、龍之升騰與星極交錯以觸發、動作和到期時間判斷；仍不自動施放會位移的龍炎衝／墜星衝。

參照：[官方忍者指南](https://na.finalfantasyxiv.com/jobguide/ninja/)、[官方蝰蛇劍士指南](https://na.finalfantasyxiv.com/jobguide/viper/)、[The Balance](https://www.thebalanceffxiv.com/)、[RSR](https://github.com/FFXIV-CombatReborn/RotationSolverReborn)、[PromeRotation](https://github.com/PromeRotation)。離線回歸可驗證狀態與動作關聯；國際服的移動、爆發窗口與實際延遲仍待測試。
