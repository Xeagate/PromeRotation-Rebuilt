# 機工士 MCH：技能觀念與實際送出路徑

以 [The Balance 開場](https://www.thebalanceffxiv.com/jobs/ranged/machinist/openers/)、[基本指南（兩分鐘、電量與 AoE）](https://www.thebalanceffxiv.com/jobs/ranged/machinist/basic-guide/) 的循環概念為主，另比較 外部循環參考 女王與溢出判定 及 外部資料 登錄 外部職業參考 的人偶判定；以[官方機工士指南](https://na.finalfantasyxiv.com/jobguide/machinist/)核對等級與狀態。

| 項目 | 觀念 → 觸發 → 原生判定 → 取捨 |
| --- | --- |
| 開場 | 空氣錨首發的電量有價值，不拿普通連段取代；實際按順序讀空氣錨、鑽頭、飛鋸、掘地飛輪。掘地飛輪短暫等待原生變招，觀察到 60 電後的人偶是本次開場動作。野火先確認實際弱化，再安排全金屬與能打進窗口的過熱技。與 The Balance 有別的是不代預拉／預先整備或用藥。 |
| 偶數爆發 | 把其中一輪超荷用槍管加熱的免費狀態，另一輪用 50 熱，不因有熱就全部花在窗口前；兩次用已觀察的過熱跳轉計數。9 秒內工具即將轉好時，不開會阻擋它的新超荷；不足合法插技或即將結束時不假報已送出。 |
| 電量取捨 | The Balance 的 60 開場、90 第一個奇數、100 偶數用於不同強化窗。外部循環參考 依下一武器技是 +10／+20 避溢出，外部職業參考 遇到 90 且短時間內加電也會先用。Xaiver 將「會超過 100 就先派」設為硬優先，90＋10 不是溢出；以實際等級、充能、工具冷卻及過熱預測能否回滿，不保證停手後還有 100。 |
| 單體／群體 | 維持飛鋸／掘地飛輪等獨立冷卻，整備儘量不滿層。群怪先確認已有交戰的錐形目標，數量足才切換填充與過熱武器技；這是保守抽樣，不把預測當作實際命中，也不自動站樁噴火。 |
| 同步／插技 | 熱彈／空氣錨兩階都使用自身的工具冷卻，不誤用共用 GCD 倒數。低等以砲塔取代女王，高等鑽頭雙充能；超荷實際短 GCD 只能插一次，不改動畫鎖、作用範圍、目標與 PvE 開關。 |

程式與測試：[原生行動轉接](../../src/DalamudPlugin/PvE/MachinistAutoRotation.cs)、[爆發純規則／追蹤](../../src/RotationEngine/Jobs/PhysicalRanged/MCH/XaiverMachinistLivePolicy.cs)、[電熱預測](../../src/RotationEngine/Jobs/PhysicalRanged/MCH/XaiverBatteryPlanner.cs)。國際服木樁首輪和完整兩分鐘均仍待實錄。
