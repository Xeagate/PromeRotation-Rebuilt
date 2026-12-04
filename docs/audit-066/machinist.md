# 機工士 MCH 逐項核對

參照：[The Balance 開場](https://www.thebalanceffxiv.com/jobs/ranged/machinist/openers/)、[兩分鐘與群體指南](https://www.thebalanceffxiv.com/jobs/ranged/machinist/basic-guide/)、[RSR 的女王與技能優先實作](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Ranged/Machinist/MCH_Reborn.cs)、[PromeRotation 登錄的 MirukuACR 機工士實作](https://github.com/MilkVio/MirukuACR-TC/tree/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/DPS/Machinist)、[官方 PvE 頁](https://na.finalfantasyxiv.com/jobguide/machinist/)。

| 項目 | 逐項核對的技能與現行判定 | 驗證與限制 |
| --- | --- | --- |
| 開場 | 空氣錨 → 鑽頭 → 迴轉飛鋸 → 掘進機；原生掘進機確認延遲時不誤跳，實際 60 電派女王；確認自身野火再接全金屬爆發、超荷。 | 純狀態／原生接線回歸；不自動預拉、用藥或脫戰預整備。 |
| 一分鐘／兩分鐘循環 | 奇數窗口只在適合時排 90 電；偶數以 100 電為目標，90＋10 可剛好滿，90＋20／100＋10 先派女王。爆發預留 50 熱＋槍管加熱的免費超荷；實際過熱確認後才把計數加一。 | 9 秒內有工具就不開超荷；剩餘原生時間不足不硬湊 2/2。 |
| 單體常態 | 迴轉飛鋸、掘進機、空氣錨及鑽頭使用各自的原生就緒；整備以實測充能和下一個可用武器技防溢出。分裂／獨頭／狙擊連擊、熱彈與空氣錨均核對加電；雙重將軍／將死按原生充能，短 GCD 只插一個。 | 程式與回歸，國際服按鍵回放待測。 |
| 群體 | 掘進機／飛鋸仍先；只有既有戰鬥目標與玩家／隊友已交戰的怪被取樣。近錐形抽樣 3 隻起才優先用散射或生化槍，6 隻起用自動弩，其餘以正常單體連擊或過熱技為主。 | 6 隻採用指南的保守「額外插技都能濺射」門檻。取樣不是伺服器命中結果；未採用濺射受地形影響時的較低門檻。火焰放射器需長時間站樁、目標停留和後續冷卻空檔，沒有可靠實機訊號前仍手動。 |
| 等級同步 | 熱彈 4 → 76 升級成空氣錨，兩個階級都納入 40 秒工具的九秒前保護。同步時鑽頭單充能，94 後依實際雙充能；未解鎖女王時依原生砲塔替換。 | 不從高階技能名稱猜冷卻；關閉的技能不納入九秒判定。 |
