# 0.1.66 治療職業逐項檢查：WHM／SCH／AST／SGE

**驗證範圍：** 目前 PvE 實作對照官方技能資料、三個參考來源及離線回歸，不是國際服實戰紀錄。攻略中的倒數預讀、藥水、固定隊團減軸與不同 GCD 配速不等於自動循環；Xaiver 不代玩家戰前拉怪、移動、轉火或自行指定占星卡牌隊友。精確起手秒數、伺服器變身延遲與中途停手後的校正仍待實機驗收。

## 白魔法師 WHM

| 檢查項 | 參考與目前實作 | 驗證／限制 |
| --- | --- | --- |
| 開場 | The Balance 以填充及 Dia 進入 Presence of Mind；Xaiver 只在進戰後補自己的 Dia（16532，狀態 1871），並在合法插技位考慮 Presence of Mind（136）與 Assize。 | 不自動預讀；未驗證與攻略完全同秒。 |
| 120 秒循環 | 觀察到自身 Sacred Sight（3879）且遊戲確認就緒才送 Glare IV（37009）；不把它當 Stone／Glare 升級。Afflatus Misery 仍須 Blood Lily 滿三格。 | 新增 Sacred Sight 接線回歸；三發 Glare IV 是否均落入團輔待實測。 |
| 單體／群體／同步 | ST 同來源 Aero→Dia、Stone→Glare；AoE Holy／Holy III 8y，Assize 的傷害半徑 20y。未解鎖、停用或範圍不夠走原生可用替代。 | 已核對同步階級及兩個範圍分開判斷，不假設低階有 Lily。 |
| 治療覆寫 | 治療優先；25% 以下既有救援目標可用 Benediction；群補先看 Lily 及受傷友方的 Medica II／III 覆蓋，不只看施法者。 | 已有嚴重度及覆蓋回歸；Asylum、Bell 不按固定團本軸自動預鋪。 |

參考：[The Balance 開場](https://www.thebalanceffxiv.com/jobs/healers/white-mage/openers/)；[RSR White Mage：Glare IV、Holy、Aero](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Healer/WhiteMage/WHM_Reborn.cs#L395-L460)；[Prome 生態 Miruku 白魔](https://github.com/MilkVio/MirukuACR-TC/tree/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Healer/WHM) 的 Glare IV resolver 核對狀態，其可見專用開場為 90 級 TOP，不能當作通用 100 級範本；[官方指南](https://na.finalfantasyxiv.com/jobguide/whitemage/)。

## 學者 SCH

| 檢查項 | 參考與目前實作 | 驗證／限制 |
| --- | --- | --- |
| 開場 | Biolysis（16540，1895）與 Broil 先進攻擊；Chain Stratagem（7436）走進戰、原生可用、目標尚未有 1221 的傷害插技。 | 不自動預召妖精、預讀或照搬攻略團輔延遲。 |
| 120 秒循環 | Baneful Impaction（37012）要已觀察到自身 Impact Imminent（3882）。Energy Drain（167）不吃最後一格超流，Aetherflow 在 0／1 格可經原生冷卻補充。 | 覆蓋狀態與資源判斷；Energy Drain 進團輔數量待實測。 |
| 單體／群體／同步 | ST 同源 Bio → Ruin／Broil，移動時可用 Ruin II；AoE Art of War 家族 5y。Ruin 17869、Ruin II 17870、Physick 190、Energy Drain 167 只認 SCH 類別 29，不和 ACN 同名技能互刪。 | 已有分類與範圍回歸；近戰距離及施法延遲待實測。 |
| 治療覆寫 | 群補考慮 Indomitability／Whispering Dawn（玩家指令 16537）；有 Seraphism 時接受已確認的 Adloquium→Manifestation（37015）、Succor／Concitation→Accession（37016）。 | 本版新增兩個原生變身的接線回歸；不代玩家開 Seraphism 或配置 Sacred Soil 團減。 |

參考：[The Balance 學者指南及 Seraphism](https://www.thebalanceffxiv.com/jobs/healers/scholar/basic-guide/#seraphism)；[RSR Scholar：爆發、超流、盾變身](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Healer/Scholar/SCH_Reborn.cs#L473-L572)；[Prome 生態 Miruku 學者](https://github.com/MilkVio/MirukuACR-TC/tree/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Healer/SCH) 核對超流保留、連環計及毒炎衝擊；其 Ultimate 起手不是通用 100 級範本；[官方指南](https://na.finalfantasyxiv.com/jobguide/scholar/)。

## 占星術士 AST

| 檢查項 | 參考與目前實作 | 驗證／限制 |
| --- | --- | --- |
| 開場 | Combust／Malefic 入戰，第一個合法的傷害插技優先考慮 Divination（16552）。 | 不自動預設 Earthly Star、預讀、牌序與藥水；未對照實戰秒數。 |
| 120 秒循環 | Oracle（37029）須實際可用，Lord（7444）是自身 20y；依自身 Divination（1878）、技能停用或下一次 Draw 是否就緒決定。The Balance／The Spear（37023／37026）只發給玩家指定的存活隊友焦點，保留已生效的同名卡（3887／3889）。 | 已檢查玩家焦點未被改動、原生可用與卡槽；未做全自動發牌。 |
| 單體／群體／同步 | 同來源 Combust 家族；Malefic→Fall Malefic；群怪用以敵方為中心的 Gravity 家族。低階沒有解鎖 Minor Arcana 時，不能假設有王冠牌。 | 原生技能／變身就緒檢查；沒有自動多目標掛 DoT。 |
| 治療覆寫 | 兩位近處受傷才選群體。已持有 Lady of Crowns（7445）作自身群療，不為治療自動抽牌；Celestial Opposition、Essential Dignity、Celestial Intersection 為備援。Aspected Helios→Helios Conjunction 檢查受傷友方狀態（836／3894）。 | 本版新增 Lady 精確變身及治療分流回歸；Lord 不會誤進治療路徑。 |

參考：[The Balance 占星技能與發牌指南](https://www.thebalanceffxiv.com/jobs/healers/astrologian/basic-guide/)；[RSR Astrologian：王冠、治療、團輔](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Healer/Astrologian/AST_Reborn.cs#L291-L446)；[Prome 生態 Miruku 占星](https://github.com/MilkVio/MirukuACR-TC/tree/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Healer/AST) 核對王冠為自身施放，標準開場及無倒數開場沒有混用；[官方指南](https://na.finalfantasyxiv.com/jobguide/astrologian/)。

## 賢者 SGE

| 檢查項 | 參考與目前實作 | 驗證／限制 |
| --- | --- | --- |
| 開場 | 進戰才用 Eukrasia，確認量譜後匹配自己的 Eukrasian Dosis；近距離用 Phlegma，其他用 Dosis。Prome 有 Dosis、群盾、Toxikon 等不同起手，Xaiver 不照搬戰前盾。 | Eukrasia 必須已觀察到，且只消耗程式自己預備的狀態；首發 Phlegma 與團輔對齊待驗收。 |
| 60／120 秒窗口 | Lv92 Psyche（37033）只進傷害插技；零 Addersgall 且 Rhizomata 不可用仍可落到 Psyche。Phlegma 依原生充能與距離，不宣稱每輪團輔均保留兩發。 | Psyche、Rhizomata 備援回歸。 |
| 單體／群體／同步 | Eukrasian Dosis 依 30／72／82 級；82 級 Eukrasian Dyskrasia（37032，3897）及 Dyskrasia 家族 5y；同來源 DoT 互斥。 | 分類 181、原生變身與 5y 接線；不主動轉目標上毒。 |
| 治療覆寫 | 群體 Ixochole／Physis；危急單體可用有資源、原生就緒的 Taurochole（24303），既有 Kerachole／Taurochole（2618／2619）不覆蓋，退回 Druochole。 | 本版新增資源、不疊狀態及既有目標回歸；不自動指定 Kardia 或預鋪盾。 |

參考：[The Balance 賢者指南](https://www.thebalanceffxiv.com/jobs/healers/sage/basic-guide/)；[RSR Sage：Psyche、Taurochole、Physis](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Healer/Sage/SGE_Reborn.cs#L183-L346)；[Prome 生態 Miruku 賢者](https://github.com/MilkVio/MirukuACR-TC/tree/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Healer/SGE) 核對 Psyche 與 Addersgall 治療 resolver；[官方指南](https://na.finalfantasyxiv.com/jobguide/sage/)。

**重跑：** PYTHONDONTWRITEBYTECODE=1 python -m unittest discover -s tests/distribution；純規則另見 XaiverHealerLivePolicyTests。Prome 參照[社群驗證登錄](https://github.com/PromeRotation/PromeRotation-CommunityRegistry/blob/main/Verified/VerifiedOpenSourceACR.json)中的 MirukuACR-TC，不把外部工具當作 Xaiver 的測試結果。
