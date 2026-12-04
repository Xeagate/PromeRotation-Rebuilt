# 0.1.67 治療：四職逐項接線檢查

**範圍：**驗證實際呼叫與隔離測試，不宣稱國際服實戰完全等效。每職均無自動預讀拉怪、藥品、走位、轉火或指定隊友。以下「就緒」指英文字串與職業原始列／明列調整列一致、技能開關許可、詠唱與移動相容、`GetActionStatus` 為成功、最後仍由 `UseAction` 原生接收。送出不等於遊戲確認生效；依狀態消耗的技能仍重讀量譜／狀態。兩到三秒只是 DoT 續期保守容差，並非團本最佳時間。

**來源權重：**先以 The Balance 的開場與循環原理為基準；RSR、PromeRotation 社群檔案只輔助核對原生技能接線，若補丁版本有衝突，以當前官方技能表及 PvE 遊戲列裁決。
## 白魔法師 WHM

| 階段 | 觸發 → 確認／備援 |
| --- | --- |
| 開場與週期 | 已進戰、沒治療需求 → Aero／Aero II／Dia 自身 DoT 不在時才補；插技位、Presence of Mind（136）與 Assize 原生就緒才放。自身 Sacred Sight（3879）才允許 Glare IV（37009），它不是普通填充升級。Blood Lily 三格才候選 Afflatus Misery。 |
| 單體／群體／同步 | 單體 Stone→Glare 家族；群怪 8y Holy／Holy III，離開範圍退回單體；Assize 傷害半徑獨立 20y。未解鎖的技能不強行送出。 |
| 治療中斷 | 既定活人低於 70% 優先治療，極低血救援（≤25%）考慮 Benediction；兩人近處受傷走群療，Medica II／III 的持續治療選擇按受傷隊員覆蓋而非施法者。 |

[The Balance 起手](https://www.thebalanceffxiv.com/jobs/healers/white-mage/openers/)；[RSR White Mage：傷害與異常替補](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Healer/WhiteMage/WHM_Reborn.cs#L395-L460)；[Prome 登錄 Miruku 白魔的 Glare IV 及起手目錄](https://github.com/MilkVio/MirukuACR-TC/tree/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Healer/WHM)。Miruku 可見的專用 TOP 90 級開場不等同 100 級標準開場；完整三發與集體增益對齊仍待驗收。

## 學者 SCH

| 階段 | 觸發 → 確認／備援 |
| --- | --- |
| 開場與週期 | 無傷員 → Bio／Bio II／Biolysis 自身 DoT 及 Broil 填充；Chain Stratagem（7436）只在敵方未見 1221 且原生就緒時提出；自身確認 Impact Imminent（3882）才能送 Baneful Impaction（37012）。Energy Drain 保留一格治療，Aetherflow 0／1 格可按冷卻補充。 |
| 單體／群體／同步 | Ruin→Broil，移動退 Ruin II；5y Art of War。SCH Ruin 17869、Ruin II 17870、Physick 190、Energy Drain 167 不採 ACN 同名列，避免同步後載入失敗。 |
| 治療中斷 | 先進入受傷路徑再考慮傷害。GCD 認 Adloquium→Manifestation（37015）、Succor→Concitation／Accession（37016）；不自動啟動 Seraphism。群傷依原生就緒選 Indomitability／Whispering Dawn，單傷 Lustrate 或法術。 |

[The Balance 學者指南／Seraphism](https://www.thebalanceffxiv.com/jobs/healers/scholar/basic-guide/#seraphism)；[RSR Scholar：爆發及盾變身](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Healer/Scholar/SCH_Reborn.cs#L473-L572)；[Prome 登錄 Miruku 學者：超流保留、連環計、毒炎衝擊](https://github.com/MilkVio/MirukuACR-TC/tree/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Healer/SCH)。未實作妖精預置、Sacred Soil 指定點或團本精準刷超流。

## 占星術士 AST

| 階段 | 觸發 → 確認／備援 |
| --- | --- |
| 開場與週期 | 已進戰、無治療需求 → Combust／Malefic；Divination（16552）原生就緒插入，Oracle（37029）經原生資格；Lord（7444）只在自己 20y 範圍及當前／下一次 Draw 所屬條件合適時。 |
| 單體／群體／同步 | Combust 同來源狀態（838／843／1881），Malefic 到 Fall Malefic，AoE Gravity 以敵人為中心。低於 Lv70 不會出現王冠變身；Lord／Lady 都從 Minor Arcana 認確切列。普通卡只送使用者指定焦點，還是同一位存活隊友且不重覆自身或他人的同牌。 |
| 治療中斷 | 群傷可消耗原生已持有的 Lady（7445），不能在群療路徑誤用 Lord 或自動抽牌；Essential Dignity／Celestial Intersection 對同一救援目標，Aspected Helios→Helios Conjunction 檢查本人的 HoT（836／3894）是否已覆蓋受傷隊友。 |

[The Balance 占星技能／牌組](https://www.thebalanceffxiv.com/jobs/healers/astrologian/basic-guide/)；[RSR Astrologian：Lord、Lady、Divination](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Healer/Astrologian/AST_Reborn.cs#L291-L446)；[Prome 登錄 Miruku 占星的開場與王冠程式](https://github.com/MilkVio/MirukuACR-TC/tree/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Healer/AST)。Earthly Star 預鋪、完整自動牌序不在此實作範圍。

## 賢者 SGE

| 階段 | 觸發 → 確認／備援 |
| --- | --- |
| 開場與 60／120 秒 | 進戰後可為 DoT 開 Eukrasia；只接受已觀察量譜和明列變身。近距離 Phlegma、否則 Dosis；傷害插技位 Psyche（37033）按原生就緒，Rhizomata 沒法用時不擋 Psyche。 |
| 單體／群體／同步 | Eukrasian Dosis 隨 30／72／82 等級切換，82 級 Eukrasian Dyskrasia（37032，3897）及 Dyskrasia 需在 5y；若已準備 Eukrasia 而目標遠離、不再需要 DoT，或屬手動準備，本版只讓 Phlegma（≤6y）或有 Addersting 的 Toxikon 作備援，不動 Dosis／Dyskrasia 或手動盾。若兩個備援都不可用，保留給玩家。 |
| 治療中斷 | Ixochole／Physis 群補；單救有 Addersgall、血量 ≤45% 且無 2618／2619 時用 Taurochole，否則 Druochole；既有己方自動 Eukrasia 可轉為確切 Eukrasian shield，但不消耗手動準備。 |

[The Balance 賢者指南](https://www.thebalanceffxiv.com/jobs/healers/sage/basic-guide/)；[RSR Sage：Psyche／治療](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Healer/Sage/SGE_Reborn.cs#L183-L346)及[變身處理](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Healer/Sage/SGE_Reborn.cs#L476-L639)；[Prome 登錄 Miruku 賢者：Eukrasia、Phlegma、Toxikon 與各種起手](https://github.com/MilkVio/MirukuACR-TC/tree/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Healer/SGE)；[官方技能](https://na.finalfantasyxiv.com/jobguide/sage/)。不自行指定 Kardia、不預設團輔內兩發 Phlegma。

**測試入口：** tests/distribution/test_healer_rotation_availability.py、test_astrologian_card_wiring.py 與 XaiverHealerLivePolicyTests。Prome 指其[已驗證社群實作登錄](https://github.com/PromeRotation/PromeRotation-CommunityRegistry/blob/main/Verified/VerifiedOpenSourceACR.json)，不是核心插件等效或實測證明。
