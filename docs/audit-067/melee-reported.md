# 龍騎士與狩魂者：失序原因和技能觀念

## 龍騎士 DRG

[The Balance 基本指南](https://www.thebalanceffxiv.com/jobs/melee/dragoon/basic-guide/)與[同步／練等攻略](https://www.thebalanceffxiv.com/jobs/melee/dragoon/leveling-guide/)為主要循環參照；與[官方技能說明](https://na.finalfantasyxiv.com/jobguide/dragoon/)、[RSR 終結優先順序](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Melee/Dragoon/DRG_Reborn.cs#L258-L270)及 [PromeRotation 登錄的 Miruku 龍騎腳本](https://github.com/MilkVio/MirukuACR/blob/6aa940d972eb16822c96cc637ee04c8558f03de7/MilkVio/DPS/Dragoon/DragoonRotation.cs#L64-L100)交叉核對。Miruku 的 70–80／90／100 特定開場不等同任何遭遇都使用的程式。

- 開場先讓槍氣分支建立增益，再安排增傷能力；重複爆發不把傷害技的名字「存在」當成已觸發，龍劍看預定且原生可用的下一攻擊。本人 DoT 留量及實際槍氣決定增益分支，切目標不得把舊弱化當作新目標有。
- 正確的單體連段在 64 級之後仍是**第四段接第五段 Drakesbane**，不是看到升級就跳過第四段。先確認 Fang／Wheeling 熱鍵是否已真的變成 36952；只有合法原生就緒，或者同一目標上有可核實且未過期的上一段、原生連段兼容時才補判定。
- 單體與群體切換時，原生可繼續的連段優先，不用新起手砍斷。同步界線保留未習得 Drakesbane／Raiden 的合法低階分支。跳躍後的已確認追擊可以使用，會位移的起手不自動按。
- 回歸檢查兩條母列、切目標不借用前一招、有效／無效的舊連段樣本及防雙發。實際伺服器何時更新熱鍵仍須國際服施放紀錄。

## 狩魂者 RPR

以 [The Balance 基本指南](https://www.thebalanceffxiv.com/jobs/melee/reaper/basic-guide/)的死亡烙印、資源池與化身循環為主，對照[官方技能](https://na.finalfantasyxiv.com/jobguide/reaper/)、[RSR 相關條件與優先序](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/tree/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Melee/Reaper)與 [PromeRotation 登錄的 Miruku 對應職業](https://github.com/MilkVio/MirukuACR/tree/6aa940d972eb16822c96cc637ee04c8558f03de7/MilkVio/DPS/Reaper)的耗魂和爆發流程。外部方案追求的雙化身時機不等同每次轉階段都能安全達成。

- 死亡烙印是現有目標上由本人施加的傷害增益；先有可用的烙印與魂資源，再安排團輔／暴食，不讓單體或群體資源消耗搶掉已出現的 Soul Reaver／Executioner。
- 化身中普通 Gibbet／Gallows、Blood Stalk／Grim Swathe 即使名稱母列可用，也**不等於**原生收割／妖異技已就緒。等待原生確實變招及可用，最後一層保留給團契，實際過快的 Reaping GCD 只有一次插技。不同步或確實停用團契時保留其餘合法分支。
- Plentiful Harvest 與 Perfectio 不從本地上一招猜；檢查本人狀態、原生 Communio 替換及施放合法性。快過期的完人優先，避免被死亡烙印刷新擠掉。單／群用正確姿勢及技能族，不自動位移。
- 回歸涵蓋原生母列尚未變換、完人已觸發、團契與短 GCD。國際服仍需核對化身次數、讀條與落地時序。
