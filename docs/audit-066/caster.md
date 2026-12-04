# 0.1.66 法系 DPS 逐項對照

基準：Xaiver 0.1.64；下表「Xaiver」包含本批候選變更。這是**程式碼與規則比對，不是國際服施放紀錄**。「待驗收」表示仍須在 API 15 國際服觀察原生施放、實際 GCD／延遲及資源變化。所有職業仍需使用者啟用並先進入 PvE 戰鬥；[戰鬥入口](../../src/DalamudPlugin/CombatAutoRotation.cs#L161-L198)明確不代開怪，因此沒有倒數預讀、預先繪圖、代喝爆發藥或固定時間線腳本。AoE 是使用者所選模式，不等同 RSR 的自動目標數與技能特定閾值。目標、動畫鎖、施法鎖、原生合法性與短／長 GCD 插入限制仍在。

版本界線：公開 The Balance 頁面的適用標籤並不一致（例如 SMN 7.55、PCT 開場 7.4），以官方 PvE 技能說明確認資源、等級與狀態，不沿用舊版傷害數值。RSR 固定在 `ab85a41d0d1f9a009bbd45aacca3f55ab282eb90`（對照的 Reborn 參考類別標示 7.58）。PromeRotation 本身僅公開 SDK／範例及社群索引；實際比的是 [官方 CN/GL 索引][prome-index]列出的 [MirukuACR 原始碼][miruku]（`6aa940d972eb16822c96cc637ee04c8558f03de7`；README 自述 API15 **國服**高難），及 [TC 索引][prome-tc]所列 [MirukuACR-TC][miruku-tc]（README 自述 API13 繁中服）。索引收錄不能證明國際服相容。下表的黑魔缺項是指**此次檢查的 MirukuACR 提交**，不是整個社群沒有黑魔方案。未載入、編譯或複製其程式碼。

| 職業 | 階段 | The Balance 對照 | RSR（固定版） | 可取得的 Prome 社群方案 | Xaiver 實作與驗收差異 |
|---|---|---|---|---|---|
| 黑魔 BLM | 開場 | [5+7／備用 Flare 開場][blm-opener]：Manafont 前後安排 Fire IV 與兩次 Flare Star。 | [Flare Star／Manafont MP 計算][rsr-blm-budget]具有開場分支。 | [BLM 資料目錄][prome-blm]只有技能、狀態、QT 宣告；README 職業表未列黑魔，未見其開場類別。 | 由可施放冰／火法術起步，再用可用 Ley Lines；不執行 5+7、預讀或固定兩次 Flare Star。待驗收：100 級手動開怪、無資源時首輪不空轉。 |
| 黑魔 BLM | 循環爆發 | [基本指南][blm-guide]：在 Astral Fire 消耗 MP、以 Umbral Ice 補 MP，安排 Paradox、Polyglot、Manafont。 | [Paradox 預算][rsr-blm-budget]先保 Fire IV／Flare Star，並考慮 Manafont。 | 黑魔僅資料，無可核對的爆發控制。 | 單體只在預算足夠且尚無 Firestarter 時提交原生 Paradox；5 Soul 缺第 6 發 Fire IV 的 MP 可插 Manafont；6 Soul 先取 Flare Star；Ley Lines 以本人位置放置。測例：100 級 3 心／0 Soul，9600 MP 可用 Paradox、9599 不可。 |
| 黑魔 BLM | 單體 | [基本指南][blm-guide]：冰火交替，Thunder、Fire IV／Despair、Foul／Xenoglossy。 | [單體冰火優先序][rsr-blm-st]檢查 MP、Firestarter、Paradox 與 Thunder。 | 無可核對的單體控制程式。 | 本人 Thunder DoT 尚足不重掛；冰期先補 MP／心；火期保 Flare Star，必要時已驗證 Flare 可補 Soul；單體未學 Xenoglossy 可回退 Foul。Firestarter 回火最佳路徑及精確移動時序待實測。 |
| 黑魔 BLM | AoE | [基本指南][blm-guide]：Freeze 補 MP／心，進火用 Flare；Foul、AoE Thunder。 | [AoE 冰火分支][rsr-blm-aoe]分 MP、Umbral Hearts、目標數，部分路線用 Transpose。 | 無可核對的 AoE 控制程式。 | Fire II／High Fire II、Freeze、Flare、Flare Star、Foul 只走使用者選定 AoE。進火須過 MP／心門檻；關閉造心技能有無心保守門檻；不宣稱 RSR 仰賴目標數的最佳分支。 |
| 黑魔 BLM | 等級同步 | [官方技能][off-blm]：Lv4 Transpose、Lv35 Fire III／Blizzard III、Lv70 Foul、Lv80 Xenoglossy、Lv90 Paradox、Lv100 Flare Star。 | [同步冰火分流][rsr-blm-sync]。 | 無已核對黑魔同步方案。 | Lv4–34 可原生插 Transpose 轉相；Lv70–79 單體允許 Foul；Paradox MP 預算從 90 起，Soul 預算僅 100 起。待驗收：同步 Lv34／35、Lv70／80、Lv90／100。 |
| 召喚 SMN | 開場 | [開場][smn-opener]：Solar Bahamut／Umbral Impulse，在團輔窗插 Searing Light、Energy Drain、Sunflare／Enkindle；指南的一般順序首個元素為 Titan。 | [GCD 起手][rsr-smn-gcd]先驗證 Carbuncle／Demi；[爆發插技][rsr-smn-burst]分相位。 | [SMN 開場清單][prome-smn]列 Lv80 DollSkip、Lv100 FRU；[FRU 腳本][prome-smn-fru]有藥、Solar Bahamut 和特殊時序，不是一般木樁開場。 | 實際 PetBuddy 持續缺席且沒元素／召喚時計才補 Carbuncle；可用的 Demi 優先於剩餘元素；Searing 參照目前相位、實測可見團輔、就緒有上限。沒有特定副本 FRU 或預讀腳本。 |
| 召喚 SMN | 循環爆發 | [基本指南][smn-guide]：奇數分鐘留 Aetherflow，偶數分鐘於團輔內傾瀉並補；避免犧牲 Energy Drain 次數。 | [兩類傾瀉與溢出處理][rsr-smn-burst]。 | [SMN 解析器][prome-smn]分開處理 Searing Light、Energy Drain、Necrotize、Searing Flash 和 Demi 避溢出；設定含副本選項。 | 已知 Searing／Energy 冷卻對齊才留 Fester／Necrotize 或 Painflare；觀察到團輔就停止留存，未知時亦釋出；Further Ruin 近到期或補充將覆蓋時保 Ruin IV。待驗收：同一木樁記錄首輪、約 60 秒及 120 秒是否漏補、雙插是否卡。 |
| 召喚 SMN | 單體 | [基本指南][smn-guide]：Demi 填充、Gemshine 元素法術、Slipstream／Mountain Buster、Ifrit 的近戰跟進。 | [GCD 和可選位移][rsr-smn-gcd]把可用 Demi、Slipstream、Crimson 連技、Gemshine 分開。 | [SMN 單體及跟進解析器][prome-smn]確有 Crimson Cyclone 和 Crimson Strike；其位移可選與 Xaiver 不同。 | Ruin、Ruin III 任一原生根實際轉成 Astral／Umbral Impulse 或 Fountain of Fire 才算 Demi GCD。原生 Strike proc（4403）且 3y 內才接手動 Cyclone；不代按位移技。 |
| 召喚 SMN | AoE | [基本指南][smn-guide]：三目標時用 Tri-disaster／各 Demi AoE、Precious Brilliance、Energy Siphon／Painflare。 | [Demi／元素 GCD 優先][rsr-smn-gcd]及[插技][rsr-smn-burst]。 | [SMN 方案][prome-smn]註記有 AoE Demi／元素路徑；本對照不匯入其目標數判定。 | Outburst／Tri-disaster 任一根須確實轉成 Astral Flare／Umbral Flare／Brand of Purgatory；沒有可用的真 AoE Demi 時可回退成真的單體 Demi，不誤把原階當 Demi。 |
| 召喚 SMN | 等級同步 | [官方技能][off-smn]：Lv58 Dreadwyrm Trance、Lv70 Bahamut、Lv80 Phoenix、Lv86 Favor、Lv100 Solar Bahamut。 | [同步選擇主副召喚][rsr-smn-gcd]。 | [Miruku 開場][prome-smn]只列兩個指定副本；不代表一般同步覆蓋。 | Dreadwyrm Trance 對本人，Bahamut／Phoenix／Solar Bahamut 對敵方；只接原生已解鎖跟進。待驗收：Lv58、70、80、86、100；在 Phoenix／Solar 用敵方、在 Trance 驗證不代選敵施法。 |
| 赤魔 RDM | 開場 | [開場指南][rdm-opener]：預讀／雙詠、Embolden／Manafication、短時間近戰連段與魔法終結；團隊時序有不同選項。 | [Embolden／Manafication 緊急及攻擊插入][rsr-rdm-buff]、[終結分支][rsr-rdm-finisher]。 | [RDM 開場字典為空、實際有階段解析器][prome-rdm]；不能當作完整起手腳本。 | 已確認夠費或劍術可銜接時開 Embolden；不足可先合法 Manafication，Embolden 等待有上限，連技中不重置；沒有自動預讀與排好的雙份爆發。 |
| 赤魔 RDM | 循環爆發 | [基本指南][rdm-guide]：留平衡魔元，Embolden 下安排可用連段與 Prefulgence。 | [Manafication／Acceleration／Vice][rsr-rdm-buff]分離，避免用在已進入近戰連段。 | [RDM 解析器順序][prome-rdm]實際列 Embolden、Manafication、Vice of Thorns／Prefulgence。 | 根據可觀察 proc 與連段狀態開 buff；Prefulgence 在自己的 Embolden 內或快到期時消耗；不承諾「每 2 分鐘三套連段」。待驗收：兩輪時間、是否覆蓋未用 Swordplay、不同距離的可用性。 |
| 赤魔 RDM | 單體 | [基本指南][rdm-guide]：雙詠長短讀條、保 Verfire／Verstone；Enchanted 三連 → Verflare／Verholy → Scorch → Resolution。 | [Proc 與終結分支][rsr-rdm-finisher]及[終結優先][rsr-rdm-st]。 | [RDM GCD 解析器][prome-rdm]列相同類型終結、長短法術與本職其他能力。 | 原生短／長法術的調整讀條驗證為 0 才耗對應瞬發；大失衡先平衡、小差距避免覆蓋 proc，另一合法終結可回退；接受已核對的兩組 enchanted ST ID，續招不只辨識低階 ID。 |
| 赤魔 RDM | AoE | [基本指南][rdm-guide]：Verthunder II／Veraero II 搭配 Scatter／Impact，近距離三段 Moulinet。 | [Moulinet Deux／Trois 啟用][rsr-rdm-st]在接續時不強迫再過目標數。 | [RDM 註記][prome-rdm]列 AoE Moulinet，該公開版註解不是獨立驗證的三段自動測試。 | 已啟動的 Deux／Trois 採原生確認及 8y；改模式不丟既有連段。若勾 AoE 但該等級尚未學會或關閉全部可用 AoE，回退合法單體長讀瞬發、proc 或 Jolt，不再整個空轉。 |
| 赤魔 RDM | 等級同步 | [官方技能][off-rdm]：Lv35 Zwerchhau、50 Redoublement、52 Moulinet、60 Manafication、70 魔法終結、80 Scorch、90 Resolution、96 Grand Impact、100 Prefulgence。 | [等級、特性及 proc 門檻][rsr-rdm-buff]。 | [RDM 表][prome-rdm]沒有同步起手；不從公開 CN 設定推定。 | 起連段需 20／35／50 魔元，Lv52 前不嘗試 Moulinet；Lv96+ 用原生 Grand Impact 變化；測例與待驗收：Lv14 AoE 無技能時 Jolt 有效、Lv49 雙段成本、Lv52 近戰範圍、Lv100 Swordplay 兩組 ID。 |
| 繪靈 PCT | 開場 | [開場及兩分鐘窗口][pct-opener]：分第 2／3 GCD 開 Starry 的方案，皆假設預繪資源與合適的團輔延遲。 | [倒數與爆發設定][rsr-pct-burst]先觀察 motif、戰鬥時間與爆發開關。 | [PCT 實際方案清單][prome-pct]列 70／90／100、2／3 GCD、指定副本；[100 級 2G 腳本][prome-pct-two]含道具與準備。 | 未設固定 2G／3G，也不替使用者倒數畫；Landscape 已畫且原生 Starry 有效時於自己腳下放置。待驗收：預先手動畫圖後，落點實際生效、沒有停在瞄準圈。 |
| 繪靈 PCT | 循環爆發 | [開場及兩分鐘窗口][pct-opener]：Starry 下安排 Inspiration／Hyperphantasia、減色、Star Prism、Rainbow Bright 與合適的 Hammer。 | [團輔和繪圖冷卻][rsr-pct-burst]／[Rainbow Drip 及先後][rsr-pct-gcd]。 | [PCT 解析器][prome-pct]分離 Striking Muse、減色、加速色彩、動物炮與防 Hammer 到期；策略並非與 RSR 相同。 | 已確認 Inspiration 且 Starry／Hyperphantasia 剩 ≤7.5 秒，原生可用且調整後讀條加上0.2 秒保守餘裕仍能完成的色彩才提到 Hammer 前；Hammer ≤4 秒仍優先保它。只在近 Starry 且原生可見充能不會滿時留一個 Hammer；Rainbow Drip 須有本人 Rainbow Bright，非一般 Swiftcast。 |
| 繪靈 PCT | 單體 | [基本指南][pct-guide]：RGB 加色／CMY 減色、資源轉換、Motif／Muse。 | [Paint、Motif、Hammer、單體色彩][rsr-pct-gcd]。 | [PCT 解析器][prome-pct]明列基礎、反轉、加速與重錘。 | 只接受原生變化的 RGB／CMY 與 Hammer 連續技能；禁止過早畫 motif 或在 Starry／Hyperphantasia 重畫；能確認免費 Spectrum 就不用等 50。 |
| 繪靈 PCT | AoE | [基本指南][pct-guide]：對群用 II 色彩、合適畫／炮，按場景提前或消耗 Paint。 | [AoE 和單體墨水分支][rsr-pct-aoe]。 | [PCT 解析器][prome-pct]另列基礎 AoE、反轉 AoE。 | 原生合法 II 根優先，未啟用或同步未解鎖 II 根可回單體。保留本人姿勢／原生目標合法限制。待驗收：群怪連續三色和單體回退均能正常變化。 |
| 繪靈 PCT | 等級同步 | [官方技能][off-pct]：Lv50 Weapon Motif、Lv70 Starry Muse、Lv80 Holy in White、Lv90 Black Paint、Lv92 Rainbow Bright、Lv100 Star Prism。 | [同步與開場延遲][rsr-pct-burst]依已解鎖技能；[GCD][rsr-pct-gcd]有原生 trait 檢查。 | [多同步開場清單][prome-pct]列 Lv70／80／90／100 的特定方案。 | 維持 PvE 核對的 ClassJob=0 變化 ID、本人狀態與原生解鎖（含 Starry 34675，排除不正確同名列）。待驗收 Lv50／70／80／90／92／100；純測例含 7.5 秒邊界、未得 Inspiration、Hammer 只餘 4 秒時不得打亂。 |

源碼與測試：[CasterAutoRotation](../../src/DalamudPlugin/CasterAutoRotation.cs)、[PvE 變化列鎖定](../../src/RotationEngine/XaiverCasterActionBindings.cs)、[決策純函式](../../src/RotationEngine/XaiverCasterLivePolicy.cs)、[法系回歸](../../tests/RotationEngine.SmokeTests/XaiverCasterLivePolicyTests.cs)。不將 The Balance、RSR、Miruku 的不同決策／副本腳本混稱為「同一套」；也不將靜態決策或 CI 成功標成國際服驗收。

[blm-opener]: https://www.thebalanceffxiv.com/jobs/casters/black-mage/openers/
[blm-guide]: https://www.thebalanceffxiv.com/jobs/casters/black-mage/basic-guide/
[smn-opener]: https://www.thebalanceffxiv.com/jobs/casters/summoner/openers/
[smn-guide]: https://www.thebalanceffxiv.com/jobs/casters/summoner/basic-guide/
[rdm-opener]: https://www.thebalanceffxiv.com/jobs/casters/red-mage/openers/
[rdm-guide]: https://www.thebalanceffxiv.com/jobs/casters/red-mage/basic-guide/
[pct-opener]: https://www.thebalanceffxiv.com/jobs/casters/pictomancer/openers/
[pct-guide]: https://www.thebalanceffxiv.com/jobs/casters/pictomancer/basic-guide/
[off-blm]: https://na.finalfantasyxiv.com/jobguide/blackmage/
[off-smn]: https://na.finalfantasyxiv.com/jobguide/summoner/
[off-rdm]: https://na.finalfantasyxiv.com/jobguide/redmage/
[off-pct]: https://na.finalfantasyxiv.com/jobguide/pictomancer/
[rsr-blm-budget]: https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Magical/BlackMage/BLM_Reborn.cs#L234-L328
[rsr-blm-st]: https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Magical/BlackMage/BLM_Reborn.cs#L919-L1080
[rsr-blm-aoe]: https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Magical/BlackMage/BLM_Reborn.cs#L1356-L1444
[rsr-blm-sync]: https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Magical/BlackMage/BLM_Reborn.cs#L840-L912
[rsr-smn-burst]: https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Magical/Summoner/SMN_Reborn.cs#L203-L373
[rsr-smn-gcd]: https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Magical/Summoner/SMN_Reborn.cs#L466-L525
[rsr-rdm-buff]: https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Magical/RedMage/RDM_Reborn.cs#L91-L225
[rsr-rdm-finisher]: https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Magical/RedMage/RDM_Reborn.cs#L284-L354
[rsr-rdm-st]: https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Magical/RedMage/RDM_Reborn.cs#L415-L483
[rsr-pct-burst]: https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Magical/Pictomancer/PCT_Reborn.cs#L37-L194
[rsr-pct-gcd]: https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Magical/Pictomancer/PCT_Reborn.cs#L234-L371
[rsr-pct-aoe]: https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Magical/Pictomancer/PCT_Reborn.cs#L440-L522
[prome-index]: https://github.com/PromeRotation/PromeRotation-CommunityRegistry/blob/bc2ebc155c1cd0b91f13fc6ca48e7599ba92aad0/ACR/Featured-CNGL.json
[prome-tc]: https://github.com/PromeRotation/PromeRotation-CommunityRegistry/blob/bc2ebc155c1cd0b91f13fc6ca48e7599ba92aad0/ACR/Featured-TC.json
[miruku]: https://github.com/MilkVio/MirukuACR/blob/6aa940d972eb16822c96cc637ee04c8558f03de7/README.md
[miruku-tc]: https://github.com/MilkVio/MirukuACR-TC
[prome-blm]: https://github.com/MilkVio/MirukuACR/tree/6aa940d972eb16822c96cc637ee04c8558f03de7/MilkVio/DPS/BlackMage
[prome-smn]: https://github.com/MilkVio/MirukuACR/blob/6aa940d972eb16822c96cc637ee04c8558f03de7/MilkVio/DPS/Summoner/SummonerRotation.cs#L55-L100
[prome-smn-fru]: https://github.com/MilkVio/MirukuACR/blob/6aa940d972eb16822c96cc637ee04c8558f03de7/MilkVio/DPS/Summoner/Opener/SMN_100_FRU.cs#L8-L50
[prome-rdm]: https://github.com/MilkVio/MirukuACR/blob/6aa940d972eb16822c96cc637ee04c8558f03de7/MilkVio/DPS/RedMage/RedMageRotation.cs#L49-L97
[prome-pct]: https://github.com/MilkVio/MirukuACR/blob/6aa940d972eb16822c96cc637ee04c8558f03de7/MilkVio/DPS/Pictomancer/PictomancerRotation.cs#L72-L113
[prome-pct-two]: https://github.com/MilkVio/MirukuACR/blob/6aa940d972eb16822c96cc637ee04c8558f03de7/MilkVio/DPS/Pictomancer/Opener/PCT_100_2G_U.cs#L12-L55

