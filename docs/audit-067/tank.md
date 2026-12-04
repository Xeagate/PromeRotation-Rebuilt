# 0.1.67 坦克四職：候選、資源與送出決策

以 The Balance 的循環與資源原則為主；RSR 用於對照機器如何選優先級、保留資源及回退；PromeRotation 以[社群登錄](https://github.com/PromeRotation/PromeRotation-CommunityRegistry)指向的 MirukuACR-TC 公開程式做第三方對照。三者不全相同；目前版本的等級、消耗與效果以官方技能表及遊戲原生檢查裁決。候選成立且原生接受送出，不代表本次已由伺服器結算傷害。沒有國際服實測或指南等同宣告。

## 四職共同閘門

1. 既有手動啟停與 PvE 交戰、玩家及合法敵方目標通過後，確認現在無已排技能、動畫鎖結束，才讀每職第一個武器技的冷卻；第一招的技能開關不控制 GCD 時鐘。GCD 進行時只有插技預算足夠才會選能力。
2. [坦克適配器](../../src/DalamudPlugin/TankAutoRotation.cs)由英語遊戲資料載入已知 PvE 列；普通列須確認職業，職業欄為 0 的變形須同時核對固定列號、職業分類及名稱。重名歧義淘汰。每次候選再查 `GetAdjustedActionId`，只能在原列或白名單變形中選；基礎列及實際列都需開啟。
3. 非充能技能須 `GetActionStatus == 0` 且原生冷卻未啟動。本版調整充能技能：先採含冷卻的原生就緒；若不就緒，只有讀到正的原生充能，且僅略過冷卻後仍通過原生檢查才可進入候選。標準就緒最多補足「至少一充能」；槍刃滿兩充能、WAR/DRK 資源決策沒有憑空推導兩充能。參考[客戶端介面原始碼](https://github.com/aers/FFXIVClientStructs/blob/main/FFXIVClientStructs/FFXIV/Client/Game/ActionManager.cs#L99-L105)。
4. `Submit` 再檢查實際列開關，以敵方 ID 或自身路徑交給正常 `UseAction`。原生拒絕不記為已送出，絕不修改動畫鎖或遊戲選中目標。群怪模式不是敵人數自動最佳化。

## PLD 騎士

- **起手：** The Balance 的一般指引是在 FoF 內完成關鍵能力，2.50 GCD 的規格可將 FoF 和 Imperator 雙插；[Prome 的實際通用起手](https://github.com/MilkVio/MirukuACR-TC/blob/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Tank/PLD/Opener/Opener_PLD_General.cs#L15-L30)先固定 Fast Blade → Riot Blade → Royal Authority；[RSR](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Tank/Paladin/PLD_Reborn.cs#L147-L177)依已使用 FoF 或自身 FoF 狀態選魔法。Xaiver 不鎖在第 3 個 GCD：FoF 原生可插才出手；FoF 開啟時等待實測狀態 76 再選 Requiescat/Imperator；FoF 停用才解除等待，魔法仍須原生可用。
- **重複爆發：** Goring Blade 要自身 Ready（3847），在單體 FoF 或 proc 即將消失才可選。Confiteor → Faith/Truth/Valor 用精確變形；Blade of Honor 需自身 Ready（3831）、Requiescat/Imperator 開關和精確能力就緒。The Balance 特別保留較強 Sepulchre 等資源；目前沒有預先銀行化至下一個 FoF 的確定策略，不能宣稱每輪與指南同序。
- **單體：** 活的原生連段步驟依序 Fast Blade、Riot Blade、Halone/Royal Authority；Atonement 變形按可用候選消耗。Divine Might/魔法增強狀態消耗可用的 Holy Spirit，神聖法術不被全域近戰距離擋下；若無可用法術，僅對已交戰且 20y 內敵人嘗試 Shield Lob（[RSR 也有原生 Shield Lob 回退](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Tank/Paladin/PLD_Reborn.cs#L417-L432)）。
- **群怪：** 手動群怪、近距才納入 Total Eclipse/Prominence、Holy Circle、Circle of Scorn；不優先用單體 Atonement。指南是按敵數切換，Xaiver 不會計算增益下的命中覆蓋。
- **同步：** Halone/Authority 60、Spirits Within/Expiacion 86、Requiescat/Imperator 96 分流；高階確認精確列，低階保留已解鎖原列，彼此開關不得互相繞過。[The Balance](https://www.thebalanceffxiv.com/jobs/tanks/paladin/basic-guide/) · [官方技能](https://na.finalfantasyxiv.com/jobguide/paladin/)。

## WAR 戰士

- **起手：** The Balance 先建立 Surging Tempest 再使用關鍵爆發；[RSR](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Tank/Warrior/WAR_Reborn.cs#L73-L115)在 Tempest 快消失前避免觸發 Inner Release，另依充能時機規劃 Infuriate。[Prome Lv100 絕伊甸主坦](https://github.com/MilkVio/MirukuACR-TC/blob/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Tank/WAR/Opener/WAR_100_FRU_MT_FA.cs#L12-L68)依特定戰鬥可在 Storm's Eye 前用 IR，含 Onslaught；Xaiver 不採其副本、倒數或位移時序。若現同步等級、模式和技能開關能取得 Tempest（2677），先觀察它；真的無法建立才不鎖爆發。
- **重複爆發：** Infuriate 要有真實可用充能、Beast Gauge ≤50、無現有 Nascent Chaos（1897）；可防充能上限空轉，或在已觀察 Berserk/IR 且增傷成立時保留第二個爆發用法。消耗已取得的 Wrathful/Ruination Ready，須精確 Primal Wrath/Ruination 原生列；Primal Rend 尚由使用者操作，不會自動位移。未做到團輔、解放及目標可攻擊時間的完整預估。
- **單體：** Heavy Swing → Maim → Tempest 不足時 Storm's Eye，否則 Storm's Path；依實際變形使用 Inner Beast/Fell Cleave/Inner Chaos，近上限可先花資源；Upheaval 仍需遊戲就緒。
- **群怪：** Overpower → Mythril Tempest 維持增傷，Steel Cyclone/Decimate/Chaotic Cyclone 對應實際變形，Orogeny 不可用時安全回到合格單體候選。不為了維持劇本追怪。
- **同步：** Mythril Tempest 40、Storm's Eye 50、Inner Release 70、Wrath 96、Ruination 100；缺少 proc 或被禁用不額外猜測技能，繼續合法填充。[The Balance](https://www.thebalanceffxiv.com/jobs/tanks/warrior/basic-guide/) · [官方技能](https://na.finalfantasyxiv.com/jobguide/warrior/)。

## DRK 暗黑騎士

- **起手：** The Balance 7.5 以 Darkside、Living Shadow 和相鄰能力進入初始窗口；[RSR 的 Living Shadow 區段](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Tank/DarkKnight/DRK_Reborn.cs#L243-L272)及[Prome 絕伊甸主坦](https://github.com/MilkVio/MirukuACR-TC/blob/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Tank/DRK/Opener/DRK_100_FRU_MT.cs#L16-L60)不同：後者固定配對早期 Salted Earth 和 Living Shadow。Xaiver 讀活影、Darkside、目前 MP/原生就緒，不照副本固定秒表送出。
- **重複爆發：** 活影實際在場或看到團輔才視為爆發。在 Living Shadow 倒數 ≤12 秒時儲血，除非免費 Delirium、已在爆發或下一技預估會溢出；MP 施法耗 3000，70 級後保留 3000 給減傷，獲 Dark Arts 可免費花。近下輪時保留 MP，Darkside 即將消失、預計溢出或實際爆發才提前花；Shadowbringer 需 Darkside，防滿充能、放在爆發或離 Living Shadow 遠。參見[策略](../../src/RotationEngine/XaiverDarkKnightPolicy.cs)與[RSR爆發判斷](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Tank/DarkKnight/DRK_Reborn.cs#L419-L438)。
- **單體：** Hard Slash → Syphon Strike → Souleater 與 Bloodspiller；Scarlet Delirium → Comeuppance → Torcleaver 以原生變形驗證。Scorn 自身存在才允許 Disesteem，通常保護已開始的強化連段。近距無合格候選時可依法回到 Unmend；已取得的 Salt and Darkness 仍需原生確認，不推算既有地面區域位置。
- **群怪：** 近距才建 Unleash/Stalwart Soul、Quietus/Impalement，自身 AoE 回退不會搶掉遠距 Unmend；選可用 Flood、Abyssal Drain。讀到玩家近不表示確認每個怪物都位於地面效果。
- **同步：** 低等 Delirium（1972）、高等（3836/真實變形）才代表相關免費資源；僅 Blood Weapon（742）不等於高階變形。未解鎖活影不永久鎖資源。[The Balance 7.5 起手](https://www.thebalanceffxiv.com/jobs/tanks/dark-knight/openers/) · [官方技能](https://na.finalfantasyxiv.com/jobguide/darkknight/)。

## GNB 絕槍戰士

- **起手：** The Balance 建議依遇敵安排 No Mercy 時機，[Prome 公開範例](https://github.com/MilkVio/MirukuACR-TC/blob/3a4f9299474e658e6a80b67cfb11036b9bca789e/MilkVio/Tank/GNB/Opener/Opener_GNB_Simple.cs#L14-L30)明標「測試起手」，確認 Bloodfest → No Mercy 但不足以代表全套爆發。[RSR](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Tank/Gunbreaker/GNB_Reborn.cs#L303-L326)原生可用才補彈。Xaiver 先確認 Bloodfest 未生效且現有彈數可容納新增一整個基本彈匣，才補彈，再排 No Mercy；不引用 pre-pull 防禦。
- **重複爆發：** No Mercy、Bloodfest 和實際 Ammo 實時讀取；兩個冷卻皆 ≤5 秒且彈匣近滿時可用合格 spender，為下個插技及產彈留空間，並非誤把 Bloodfest 當成覆蓋彈匣。Double Down 要兩彈；Reign 或 Sonic Break 的 Ready 即將過期時於已開始連段之後先用，否則優先爆發。滿兩充能分支必須實測兩充能才觸發。暫時彈匣結束、兩輪 No Mercy 確切順序仍待木人驗證。
- **單體：** Keen Edge → Brutal Shell → Solid Barrel；Burst Strike/Hypervelocity，Gnashing → Savage Claw → Wicked Talon 用原生連段與變形，Reign → Noble Blood → Lion Heart 只依精確變形，不能讀錯 Gnashing gauge。
- **群怪：** Demon Slice → Demon Slaughter、Fated Circle → Fated Brand；Ready to Raze（3839）且精確變形時以自身為目標（原生 0y、範圍 5y），其他 Continuation 後續仍用同一敵人；[RSR](https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/ab85a41d0d1f9a009bbd45aacca3f55ab282eb90/RotationSolver/Rotations/Tank/Gunbreaker/GNB_Reborn.cs#L70-L106)另列 Fated Brand 及單體追擊，沒有把範圍技能一律對著敵人送。
- **同步：** 基礎容量 Lv30 起 2、Lv88 起 3，Bloodfest 暫時 4/6；Double Down 90、Fated Brand 96、Reign 100 待比對實際同步木人行為。[The Balance](https://www.thebalanceffxiv.com/jobs/tanks/gunbreaker/openers/) · [官方技能](https://na.finalfantasyxiv.com/jobguide/gunbreaker/)。

**驗證範圍：** 十一項 tank distribution 程式接線測試通過，其中兩項檢查充能雙條件是否接上。並未呼叫國際服客戶端，仍須 CI 建置並於遊戲內實際檢查「零觀測充能但正常原生就緒」「部分充能但原生拒絕」「同職二段爆發」。
