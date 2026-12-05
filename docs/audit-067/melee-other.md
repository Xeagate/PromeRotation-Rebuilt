# 0.1.67 近戰核對：武僧、忍者、武士、毒蛇劍士

**採用順序：** 先用 **The Balance** 說明開場／重複爆發和單體／群體的選擇理由；以目前的官方職業指南及 PvE 技能／狀態資料解決版本差異；最後用 外部循環參考 與 外部 社群驗證的 外部職業參考 交叉檢查原生技能條件和實現。不將任一外掛的可選設定、固定時軸、私服測試或自動位移當作 Xaiver 驗收標準。

**核對方式：** 以 `fb26d84` 為工作區基線，讀實際 `MeleeAutoRotation.Update` 分支及 `Resolve`／`Submit`，含同批次的 Kassatsu／Viper timing 改動。每列的箭頭指向程式條件，不代表遊戲已接受該序列。共同送出前置為本人角色、已進入戰鬥、合法目標、無待執行技能、動畫鎖歸零、非讀條、原生全域冷卻／插技預算、技能設定允許；原生回報就緒才嘗試送出。 [Action 資料](https://github.com/xivapi/ffxiv-datamining/blob/master/csv/en/Action.csv) 與 [Status 資料](https://github.com/xivapi/ffxiv-datamining/blob/master/csv/en/Status.csv) 為此次離線核對原生列的工具，不是實機量測。

| 職業／階段 | 實際觸發 → 原生列 → 送出檢查 | 尚未支持或需國際服驗收 |
|---|---|---|
| **武僧：開場／再爆發** | 上一個本外掛確認的上段技、尚無 Perfect Balance（110）、首獸氣欄空 → 自身 Perfect Balance；Riddle of Fire 7395 即將可用時可先安排。Riddle 7395、Brotherhood 7396 均就緒且預算容許兩插才優先 Brotherhood；Meditative Brotherhood 1182 快結束或接近暫時上限才提前花氣。 | 不宣稱已做預倒數 Meditation/Form Shift 或固定團輔的雙陰／陰陽兩套開場；未實測不同團輔與擊殺時間下的兩個完整窗口。 |
| **武僧：單體／AoE／同步** | 依 108/109/2513 形態、Fury、獸氣、陰陽選拳法；實際 Masterful Blitz 25764 替換為 Elixir Field 3545、Elixir Burst 36948、Flint Strike 25882 或 Rising Phoenix 25768 才以自身送；替換為 Celestial Revolution 25765、Tornado Kick 3543 或 Phantom Rush 25769 才以敵方送。**本批修正排除未替換的 25764**，不送預留技能列，也不錯用另一種目標。AoE 依形態打 Arm/Shadow、Four-point Fury、Rockbreaker；已停用或同步未解鎖的形態技走允許的替代拳法。 | Perfect Balance 成功後不同延遲下的三枚獸氣更新、Positional、每招實際命中目標數及低階同步均需木人/副本驗收。 |
| **忍者：開場／再爆發** | 2259 Ten／2261 Chi／2263 Jin 的路徑逐段等原生 Ninjutsu 變為 Fuma、Raiton、Suiton 2271。本人 3848 Shadow Walker → Trick 2258／Kunai 36958；Dokumori 先插須有忍氣空間及第二插預算。**本批 Kassatsu 2264 優先於天地人 7403**：合法啟用路徑且原生已好、≤2.5 秒將好、送出後最多等 1.1 秒，或本人 497 已出現，均不新開天地人；看見 497 才走強化結印。天地人依 1186、三槽原生變化，完成預備 3851 才接 Tenri 36961。 | 冷卻接近時不代表一定能在同一團輔窗口成功送出兩組；需要測前後兩輪、TCJ 被移動/目標移除/遊戲拒絕時恢復。手動 Shadow Walker 或失效已清除的自動釘選會共用同一判斷，跨怪同一 proc 的行為目前需特別驗收（以當批最終釘選修正為準）。 |
| **忍者：單體／AoE／同步** | 依 Kazematoi、原生等級／技能開關分流武器技；普通結印保留 Fuma、Raiton/Katon；Kassatsu 在 76 以上依單體 Hyosho 16492 / AoE Goka 16491，之前依 Raiton/Katon。天地人只有 70+、距離與各步開關都符合；單體 18873→18877→18881，貼近群體且本人無土遁 501 才 18875→18876→18880。TCJ 變體不混入普通結印，若沒確認 native 結果則等或停止。 | 一般結印土遁並未因此變成自動。Kassatsu 在低等同步、雙模式切換、同一怪已套別人的 DoT，以及實際網路更新間隔待測。 |
| **武士：開場／再爆發** | 優先現有的 Kaeshi，再視一閃、本人 1298 Fugetsu、1299 Fuka 和目標本人 1228 Higanbana 狀態。只有有效路徑的自輔足以完成讀條、DoT ≤3 秒，才允許 Iaijutsu 7867 → Higanbana 7489。Ikishoten／Ogi 25781／Kaeshi Namikiri 25782 與 Zanshin（3855）走遊戲原生就緒；已確認 Zanshin 會保留劍氣，正常連段末招可及時使用時不耗 Meikyo（1233）。 | 無預倒數 Meikyo、固定技速 filler/Hagakure 表；DoT 本人來源、真實詠唱及落在團輔時點仍待測。 |
| **武士：單體／AoE／同步** | 單體缺 Sen 時接 Gekko/Kasha/Yukikaze，再走 native Iaijutsu。群體 Fuga 向敵／Fuko 自身，Oka/Mangetsu 維持兩種自輔；Tsubame 16483 只在轉為 Setsugekka 16486/Tendo 36968 向敵、Goken 16485/Tendo 36967 自身才送，**本批排除未替換的預留技能列 16483**。70–71 缺 Senei 時仍可用 Guren；禁用的自輔來源不成為 Higanbana 的永久阻擋。 | 未驗每個同步級別到 Tendo 的真正過渡、原生 Kaeshi 是否由不同按鍵配置自動替換、無敵或中途移動是否讓已觀測 proc 過期。 |
| **毒蛇劍士：開場／再爆發** | 自身 3668/3669 與免費預備 3671、Offering、已提交 Vice 等狀態 → 合法 Reawaken。Tribute 定義 First/Second/Third/Fourth/Ouroboros → 只查對應兩個親本（Ouroboros 只有 Reawaken）；原生替換 ID 必須等於期望 ID，而且父、子技能皆允許、敵方就緒。短週期第一到第四世代維持一插，即使末段 Tribute 掉到 0。 | 25 ms 判定輪詢、90 ms 接受後再觀察是程式節流值，非網路／伺服器延遲或傷害保證；實測 Reawaken×2、四個 Legacy 逐一插入與 Ouroboros 結尾仍待做。 |
| **毒蛇劍士：單體／AoE／同步** | Honed Steel 3672、Honed Reavers 3772 → 替換確認後的 Fangs/Maw。四個單體終結毒液 3645–3648／兩個群體毒液 3649–3650 → 原生顯示同一終結才優先。DreadCombo 保持 Coil 或 Den 分支；Bite 3657/3658、Thresh 3659/3660、Uncoiled 3665/3666 不互借。未見對應 proc 的 Twin 不送；未見 venom 時合法終結仍可作低等/錯過 proc 回退。82–87 兩 Coils、88+ 三，90–95 四世代、96+ 加 Ouroboros、100 才 Legacy。 | 未驗每種 PvE 技能停用組合、急速／不同 FPS 時狀態實際發布時間、手動與自動穿插，以及短 GCD 是否在實機仍吃掉 Legacy。 |

## 可逐一查證的參考來源

| 職業 | The Balance（優先參考）／官方當期機制 | 外部循環參考、外部資料／外部職業參考（只交叉核對實作） |
|---|---|---|
| 武僧 | [The Balance 開場／爆發](https://www.thebalanceffxiv.com/jobs/melee/monk/openers/#burst-windows)、[基本指南：Chakra](https://www.thebalanceffxiv.com/jobs/melee/monk/basic-guide/#chakra)、[官方武僧](https://na.finalfantasyxiv.com/jobguide/monk/) | 外部循環參考 MNK_Reborn.cs：Perfect Balance、外部職業參考 MNK_100_U、MonkHelper。 |
| 忍者 | [The Balance 開場](https://www.thebalanceffxiv.com/jobs/melee/ninja/openers/)、[基本指南：Kunai 及爆發](https://www.thebalanceffxiv.com/jobs/melee/ninja/basic-guide/)、[官方忍者](https://na.finalfantasyxiv.com/jobguide/ninja/) | 外部循環參考 NIN_Reborn.cs：Burst/Kassatsu/Ten Chi Jin、原生忍術選擇、外部職業參考 NIN_100_G。 |
| 武士 | [The Balance 開場](https://www.thebalanceffxiv.com/jobs/melee/samurai/openers/)、[基本指南](https://www.thebalanceffxiv.com/jobs/melee/samurai/basic-guide/)、[官方武士](https://na.finalfantasyxiv.com/jobguide/samurai/) | 外部循環參考 SAM_Reborn.cs：Higanbana/Tendo、外部職業參考 Samurai Lv100、不同同步級別的開場。 |
| 毒蛇劍士 | [The Balance 基本指南](https://www.thebalanceffxiv.com/jobs/melee/viper/basic-guide/)、[兩次 Reawaken 的安排](https://www.thebalanceffxiv.com/jobs/melee/viper/intermediate-guide/)、[官方毒蛇劍士](https://na.finalfantasyxiv.com/jobguide/viper/) | 外部循環參考 VPR_Reborn.cs：Reawaken、群體接續、外部職業參考 VPR_100_G、ViperHelper。 |

外部 社群驗證清單 確實列出 外部職業參考。四職開放源碼查得到；並非聲稱 外部 平台核心有公開的獨立循環，或直接照搬這些開場。離線回歸、編譯與國際服驗收須分列。
