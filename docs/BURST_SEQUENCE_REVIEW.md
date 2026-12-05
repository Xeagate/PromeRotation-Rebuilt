# 21 職業爆發順序覆核：XaiverRotation 0.1.40.0

**結論：21 個一般戰鬥職業的程式碼已覆核，沒有一個能從這輪檢查判定「完整起手及兩分鐘爆發已驗收」。** 以下是在 [0.1.40.0 發布提交](https://github.com/Xeagate/XaiverRotation/tree/e9fe09c3a20bad73c14515a1bbc679f076154872) 發現的首要斷點；不是 21 套可直接照打的起手表，也不是遊戲實錄。[官方職業指南](https://na.finalfantasyxiv.com/jobguide/battle/) 用來確認技能觸發；The Balance 各頁的改版日期不一，用來核對順序與資源原則，不照搬舊版效果數值。有多種合格起手時不把其中一套寫死。

## 共通限制

- 自動循環要進入 PvE 戰鬥才啟動，不能自動執行開怪前整備、預讀或預跳；若要和攻略開場合拍，須把這些動作列為手動步驟。
- 六個執行器目前每個 GCD 最多插一個能力（`usedWeave`），因此不能照表執行需要雙插的欄位。不能直接解除這個限制：1.5 秒 GCD、長後搖能力、網路延遲與仍待伺服器確認的施放都必須保護。先建立能單插的備用順序，再針對時間確實足夠的窗口驗證雙插。
- 確認一招有送出，不等於它已命中或套上增益。後續技能應等到自身狀態、技能替換或資源真的變化，再推進。目前的 CI 可確認建置及個別規則，不能證明第二輪爆發準時。

## 逐職業對照（滿等、單體、有持續輸出時間）

| 職業 | 起手／第二輪最先要處理的問題 | 參照 |
|---|---|---|
| 騎士 | 先確認戰逃增益已生效，再接 Imperator 和悔罪鏈；目前分別按冷卻插入，沒有防止魔法鏈落在窗外。 | [The Balance](https://www.thebalanceffxiv.com/jobs/tanks/paladin/openers/) |
| 戰士 | 原初解放期間應先算獸魂與 Infuriate 的充能，再安排 Nascent Chaos 技能；目前主要等充能封頂，不能保證第二輪有正確順序。位移的 Primal Rend 保留手動。 | [The Balance](https://www.thebalanceffxiv.com/jobs/tanks/warrior/openers/) |
| 暗黑騎士 | Living Shadow 之後的 Scorn → Disesteem 未接；先補這條，再調整 Delirium 和 MP 消耗時點。 | [官方指南](https://na.finalfantasyxiv.com/jobguide/darkknight/) |
| 絕槍戰士 | 目前 Bloodfest 同時要求彈藥為零與 No Mercy 生效；若進窗沒有先清彈藥，Bloodfest 和 Reign 後續會延後。 | [The Balance](https://www.thebalanceffxiv.com/jobs/tanks/gunbreaker/openers/) |
| 白魔道士 | Aero／Dia 未接；須先補起手和後續 DoT，確認 Sacred Sight 的 Glare IV 能打完而不蓋過必要治療。 | [官方指南](https://na.finalfantasyxiv.com/jobguide/whitemage/) |
| 學者 | Chain Stratagem 和 Baneful Impaction 均未接，無法完成學者的團隊爆發；維持治療優先。 | [官方指南](https://na.finalfantasyxiv.com/jobguide/scholar/) |
| 占星術師 | 已能送出 Divination／Oracle，但缺 Draw／Play 與 Combust 的準備及資源安排。 | [官方指南](https://na.finalfantasyxiv.com/jobguide/astrologian/) |
| 賢者 | Psyche 已接，但缺 Eukrasia → Dosis 的實際施放與補 DoT 順序。 | [官方指南](https://na.finalfantasyxiv.com/jobguide/sage/) |
| 武僧 | Perfect Balance 不能只看能不能按；雙數分鐘須依身形、鬥氣及增益時長安排兩組 Blitz，避免第二組落在窗外。 | [The Balance](https://www.thebalanceffxiv.com/jobs/melee/monk/openers/) |
| 龍騎士 | Life Surge 未接；Stardiver、Dragonfire Dive 及其觸發依賴手動。完整爆發應列明手動位移與長後搖，不自動移動。 | [The Balance](https://www.thebalanceffxiv.com/jobs/melee/dragoon/openers/) |
| 忍者 | 缺 Suiton → Kunai’s Bane、Kassatsu 強化忍術以及 Ten Chi Jin → Tenri Jindo，不能完成標準開場及第二輪。 | [The Balance](https://www.thebalanceffxiv.com/jobs/melee/ninja/openers/) |
| 武士 | 明鏡與 Ikishoten 目前偏向轉好就按；先核對風月、風花、閃及劍氣，再對齊 Tendo 與 Ogi。 | [The Balance](https://www.thebalanceffxiv.com/jobs/melee/samurai/openers/) |
| 奪魂者 | 已能使用 Arcane Circle、Plentiful Harvest 和後續，但沒有為雙 Enshroud 預留資源，也沒有短 GCD 的插技安排。 | [The Balance](https://www.thebalanceffxiv.com/jobs/melee/reaper/openers/) |
| 毒蛇劍士 | 目前到 50 資源就可能消耗 Reawaken，未確保團隊窗口可連開兩次。須逐次驗證 Legacy 順序及 Ouroboros 收尾。 | [The Balance](https://www.thebalanceffxiv.com/jobs/melee/viper/openers/) |
| 吟遊詩人 | 目前要等歌曲剩 0 秒才切歌，容易拖晚下一次小步舞曲；攻略會提早切前兩首並縮短軍神。也需核對團隊增益與 Apex／Blast、共鳴箭及 Radiant Encore 的重疊。 | [The Balance](https://www.thebalanceffxiv.com/jobs/ranged/bard/basic-guide/) |
| 機工士 | 熱量足夠時，野火分支可能先於槍管加熱，導致全金屬爆發未準備就進野火。滿等單體先確認槍管加熱的狀態，再驗證「野火 → 全金屬爆發 → 超荷」和野火命中數；不同步等級及停用技能要有備援。 | [The Balance](https://www.thebalanceffxiv.com/jobs/ranged/machinist/openers/) |
| 舞者 | 技巧舞步終結後才開進攻之探戈已設判定；仍缺 Tillana 前的伶俐預留及星落舞、舞之曙光的窗內排序。 | [The Balance](https://www.thebalanceffxiv.com/jobs/ranged/dancer/basic-guide/) |
| 黑魔道士 | Manafont 等到低 MP 才考慮，沒有先排能容納兩次 Flare Star 的開場，也沒有下一輪資源準備。 | [The Balance](https://www.thebalanceffxiv.com/jobs/casters/black-mage/openers/) |
| 召喚士 | 半神的傷害插技順位可能在 Searing Light 之前；以太超流也沒有為雙數分鐘保留，須避免為了等半神而把團隊增益整輪拖晚。 | [The Balance](https://www.thebalanceffxiv.com/jobs/casters/summoner/basic-guide/) |
| 赤魔道士 | Manafication 已列在技能表但沒有自動施放路徑，因而不能保證免費魔法劍技、Embolden 與 Prefulgence 的先後。 | [The Balance](https://www.thebalanceffxiv.com/jobs/casters/red-mage/openers/) |
| 繪靈法師 | 有風景就可能開 Starry Muse，未確認武器／生物構想和調色資源已備好；第二輪也沒有保留所需資源。 | [The Balance](https://www.thebalanceffxiv.com/jobs/casters/pictomancer/openers/) |

## 驗收順序

1. 優先做機工士、赤魔、學者和吟遊的明確斷點；其餘先補缺少的必要技能，再處理時間最佳化。
2. 加可重複的滿等單體冷起手及第二輪 120 秒事件測試，涵蓋技能送出後狀態確認、資源與所有欲計入的命中，以及延遲、停用個別技能和等級同步。另測第一輪中斷後如何回到順序，而非照時間表強放。
3. 國際服用木樁記錄至少兩輪，對照自身增益、技能執行、資源與實際命中；另驗群怪、戰鬥轉階段與治療優先，滿足後才標記通過。目前這些實機結果均未驗收。

本文件只記錄檢查結果，不更改插件程式、不調整安裝版本。
