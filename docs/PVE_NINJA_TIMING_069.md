# 忍者：結印後的插技與爆發順序

依 [RotationSolverReborn 忍者循環](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Melee/Ninja/NIN_Reborn.cs) 及 [官方職業指南](https://na.finalfantasyxiv.com/jobguide/ninja/) 重新比對結印、爆發前置、天地人及資源保留。

- 普通忍術的原生 GCD 為 1.5 秒；之前固定延遲 650 毫秒才重新觀察，使名義上最多只剩 850 毫秒，低於預留的 870 毫秒安全門檻。現在更早重新觀察已確認的忍術技能列，依原生剩餘時間和動畫鎖選擇插技，短週期仍最多插一次。這不是更改或繞過遊戲動畫鎖。
- 單體水遁／群體風遁先建立爆發前置；安排生殺予奪與強化忍術，並在符合爆發條件時接天地人。保留可用的一層結印給爆發，不為等待而白白停在滿層。
- 天地人確認遊戲顯示的下一段才出招；未確認前段不跳到後段。必要的目標與原生技能條件仍保留。

CI 驗證原生判定路徑的接線與可離線重播的條件；尚未以國際服角色實戰驗收。
