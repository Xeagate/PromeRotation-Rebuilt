# XaiverRotation Dalamud API 15 preview

XaiverRotation is built independently and does not require PromeRotation, RotationSolverReborn, or a separate ACR host. It does require an API 15 Dalamud client. All 21 standard battle jobs now have opt-in PvE action-submission previews. Limited jobs are not covered. Installing and using third-party plugins remains subject to the game's rules.

## Install once and get updates through Dalamud

In `/xlsettings` → **Experimental → Custom Plugin Repositories**, add and enable:

```text
https://raw.githubusercontent.com/Xeagate/XaiverRotation/plugin-dist/repo.json
```

Save, then open `/xlplugins` and look for **XaiverRotation**. If you previously loaded a DLL via **Dev Plugin Locations**, disable and remove that development entry before installing the managed copy. This prevents loading two copies. Use the installer to check for subsequent updates rather than replacing files yourself. Client settings determine whether installation is automatic.

The feed uses immutable versioned ZIPs from green CI, with a source SHA and checksum in [latest.json](https://raw.githubusercontent.com/Xeagate/XaiverRotation/plugin-dist/latest.json). Only CI pushes to the designated `plugin-preview-ci` branch or `main` can publish, and a new assembly version is required. Dalamud/GitHub may cache the index briefly. This is a custom preview source, not official Dalamud distribution or Global in-game acceptance.

## Install the CI ZIP (fallback)

1. Download the `XaiverRotation-Dalamud-API15` artifact from a successful CI run for the intended commit.
2. In the artifact, use `XaiverRotation/latest.zip` as the packaged plugin. Unzip it to a dedicated directory, keeping the DLL, manifest and dependencies together. Do not use the outer CI bundle as the plugin archive.
3. In the intended Dalamud client, open `/xlsettings` and add the extracted `XaiverRotation.dll` under **Experimental → Dev Plugin Locations**. In `/xlplugins`, enable it from **Dev Tools → Installed Dev Plugins**.
4. Open `/xaiver`. The Combat tab is separate from the offline Rotation Lab. No rotation runs until explicitly started on a valid PvE battle target while in combat as Machinist.

These steps are for a local distribution, not an official plugin repository submission. A successful build does not prove that the Global client can load or execute the package.

## Controls and first-batch policy

- `/xaiver start`, `/xaiver stop`, and `/xaiver toggle` can be used from hotbar macros. The existing stop-on-window-close, target change, loss of combat, or job change behavior remains.
- **Single target (default):** reserves a late weave for Wildfire when Wildfire and Hypercharge are available and at least 50 Heat is observed. Pairs Hypercharge only after observing the player's Wildfire on the selected target with enough time remaining. There is no automatic Detonator request and no claim of six landed hits. When the paired burst is unavailable, the ordinary resource policy remains.
- **Group mode:** enable the Combat checkbox before starting and choose a target in a group. Uses Scattergun/Spread Shot, Auto Crossbow during Overheat when available, and Bioblaster without overwriting a confirmed own DoT on the selected target. Chain Saw/Excavator remains a priority. If an AoE action is not usable, the existing single-target lane remains available. This mode neither auto-counts nearby enemies nor retargets for the player.

## 繁體中文介面

設定、戰鬥、小型控制、診斷與職業實驗室均使用繁體中文。透過 API 15 自帶的 Noto Sans CJK 第 1 號（繁體中文）字面顯示；不需要改遊戲或衛月的語言。外觀偏好的儲存鍵與 `/xaiver`、`/xaiver control`、`/xaiver settings`、`/xaiver toggle` 均維持原樣。

## Compact Control and Job Lab

- **Compact Control** can be opened from the workspace or with `/xaiver control`. It shows the current job, combat state and capability. All 21 standard battle jobs offer manual Start/Stop. It shares the existing `/xaiver toggle` state; closing both control surfaces stops automatic rotation.
- **Job Lab** shows all 21 jobs and clearly marks their manual-start preview support. Its offline scenarios remain separate. For tanks, healers, melee and casters you can select a job, simulate action readiness, GCD/oGCD windows, single/multi-target and burst, and adjust a primary resource. Healers can switch a synthetic party HP sample. This does not read game state or send actions for those jobs.
- This control layout takes inspiration from RotationSolverReborn's separation between its compact control and status/configuration views, without bundling its assets or code. The underlying offline policy work is from this repository's PRs #37–#40.

## Tank execution preview

Paladin, Warrior, Dark Knight and Gunbreaker now share the /xaiver start, stop and toggle controls. Arm explicitly after entering PvE combat and selecting an enemy. The session is pinned to the actor, job, territory and target. It stops on combat loss, PvP, death, target change, job/territory change or closing both controls. It never changes targets, moves the player, enables tank stance, uses Provoke/Shirk, or automates defensive cooldowns. AoE mode is explicitly selected; the runner requires proximity and validates adjusted actions, gauge observations, recast readiness, and ActionManager status.

This is a first DPS-oriented tank preview: ST/area combos, representative gauge spenders, and selected burst/follow-up actions only. Full openers, encounter planning, host range/timing behavior and all live game acceptance are still pending. See the official tank job guides for mechanics.

## RSR-inspired workspace

Open the workspace with `/xaiver`. The searchable rail separates Overview, Job & Rotation, Actions, Automation & Targeting, Appearance, MCH Lab, and Diagnostics. Battle Overview shows the selected target, status, public cooldown, explicit single/group start and stop and the six most recent requests accepted by the game client. `/xaiver control` opens a compact panel. `/xaiver hud` toggles a separate display-only HUD with the actual game icon where available and the last submitted action. An accepted request is not proof that the action landed. The HUD does not activate or keep rotation running on its own.

The layout was independently developed after reviewing the [RSR navigation and control patterns](https://github.com/FFXIV-CombatReborn/RotationSolverReborn). It uses the existing Glasswork theme and the client's own skill icons. No RSR source code, assets or dependency are included. Visual/layout validation in the Global client remains pending.

## Melee execution preview

The six melee jobs now use the same explicit PvE controller. Only approved, game-ready actions are requested. No positionals are handled by moving the player, no gap-closers are submitted, and no targets are switched. Viper uses known client-adjusted combo/generation actions, and the Ninja helper only submits a two-mudra Raiton or Katon sequence if the observed client state matches each step; it halts on unrecognised or stale sequences. Opener optimisation, positional strategy and real Global behaviour are still pending. Healers have their own separately guarded preview.

## Caster execution preview

Black Mage, Summoner, Red Mage and Pictomancer can now be armed in PvE on an explicitly selected hostile target. The native adapter checks the adjusted cast time and a sampled movement state before requesting hard casts. It selects Black Mage phase transitions, Summoner's observed summon/attunement lanes (summon Carbuncle manually), Red Mage elemental balance and in-range melee, and Pictomancer motif/paint choices. It does not automate movement, resurrection, positioning or encounter timing. Full rotations and actual Global behavior remain pending.

## Healer execution preview

White Mage, Scholar, Astrologian and Sage share the explicit PvE controller. Healers consider living players from the current party only, plus yourself, and choose an in-range target below 70% HP. They prefer group healing when two qualifying party members are close enough, and defer damage until the heal gate clears. The live client's range, cast readiness and target checks still apply. No raise, rescue, card play, partner selection, retargeting, movement, or predictive encounter healing. The AoE selector only affects the damage lane. Practice this on the international client before trusting it for real encounters.

## Appearance

In `/xlplugins` open XaiverRotation's settings gear, or type `/xaiver settings`. Under **Display → Appearance** select one of 28 dark and light Glasswork presets. The choice is saved locally and applied to both Xaiver windows on the next frame. Glasswork and its embedded shaders are included in the ZIP together with the upstream MIT license and notices. In-game clicks and rendering remain pending Global client verification.

## Other physical ranged jobs

Bard/Dancer Combat previews still show read-only gauges and suggestions while off. When explicitly armed, Bard follows observed song readiness (advancing when the previous song ends), checks own DoT durations and uses a 30% target-HP heuristic for single-target DoTs. Dancer follows recognised gauge steps and refuses to finish before two or four verified steps. Target choice and dance partner are still manual. Party burst timing, encounter openers and Global client action/timing validation remain pending.

## Verification

```sh
dotnet run --project tests/RotationEngine.SmokeTests
node --test web/tests/*.test.mjs
dotnet build src/DalamudPlugin/PromeRotation.Rebuilt.Dalamud.csproj -c Release
```

The plugin build requires the .NET 10 SDK and Dalamud development references. CI packages with the API 15 SDK; check the exact commit and its artifact before delivery. Offline regressions cover level gates, minimum weave timing, waiting for an observed Wildfire debuff, mode separation, and AoE DoT reapplication guards.

**Global pending:** clean install and cold load; start/stop/toggle and stop on target change; level sync (18/45/52/72/82); Wildfire debuff ownership, actual GCD hit count and latency; AoE target shape, Bioblaster reapplication/charge behavior, and fallback when out of range. Do not mark those as verified from compiler or CI results.

## References

The independently written runtime policy separates the GCD lane, oGCD candidates, and final action readiness. Architecture references: [PromeRotation RotationTemplate](https://github.com/PromeRotation/RotationTemplate), [RotationSolverReborn](https://github.com/FFXIV-CombatReborn/RotationSolverReborn). Mechanics: [official Machinist job guide](https://na.finalfantasyxiv.com/jobguide/machinist/). Binding inputs: [XIVAPI Wildfire status](https://v2.xivapi.com/api/sheet/Status/861?fields=Name) and [Bioblaster status](https://v2.xivapi.com/api/sheet/Status/1866?fields=Name). No upstream rotation source was copied.

### 按職業設定技能

開啟 Xaiver 主視窗的「技能」頁，選擇職業（預設跟隨目前職業），從可展開的分類選取技能圖示，在右側勾選「允許自動施放」。停用狀態按職業及技能分開保存，不會影響手動施放。調整目前職業的設定時會停止正在運作的循環，請重新啟動。技能列表是遊戲資料，不代表所有列出的技能都有自動施放邏輯；不顯示道具、PvP 或系統指令。國際服遊戲內驗收尚未完成。


### 介面與操作

小型控制依「基本」、「技能」、「資源」分頁；設定中的「小型控制」可獨立隱藏 GCD 條和技能紀錄。技能分頁與主視窗共用各職業的技能設定。資源只顯示即時遊戲讀值。 `/xaiver hotkeys` 開啟快捷列巨集頁。上方的啟動／停止按鈕與小型控制共用相同的 PvE 條件，下方按鈕只複製指令，不攔截鍵盤。

介面分工參照 [PromeRotation 官方 RotationTemplate](https://github.com/PromeRotation/RotationTemplate/tree/35ad850a0530c8f81d453cf95c746317dded759f/initACR/Init/UI) 的 QT、設定、熱鍵三個介面範例。Xaiver 自行實作，不引用其外部 ACR 框架、原始碼或資產。未移植高難／日隨模式或其他超出目前循環設定的開關。


「判定」顯示和啟動按鈕相同的擋下原因，並讀取目前公共冷卻、詠唱狀態、動畫鎖、遊戲技能佇列及最近送出的遊戲技能。此頁唯讀，不預測下一個動作，也不把送出當成命中。

在「設定 → 顯示」可切換原版、日間及夜間。日間／夜間以目前的 Glasswork 主題系列切換淺色／深色；原版使用該主題原有外觀。強調色獨立於亮暗模式保存，選「主題原色」可還原。

### 國際服驗收清單

發布檢查會驗證 API 15、Windows 安裝包、更新索引、ZIP 內圖示與發布圖示一致、固定介面文字的字型範圍，以及各職業離線回歸。這些檢查不能代替實機。

- 從既有自訂來源更新後，確認職業預設、技能開關與外觀都保留。
- 在適合的 PvE 測試環境，確認不同職業的預設互不影響，關掉某技能只限制自動循環。
- 在懸浮窗或快捷列啟動，再切換目標、職業或關閉所有控制窗，確認循環停止。
- 檢查窄視窗的職業列、技能圖示、日夜外觀與繁中字型。
- 機工士野火／過熱與各職業實戰時序、等級同步仍待實機驗收。


### 原版液態玻璃

內附 Glasswork 的 `src` 已逐檔比對 [GitLab 上游 80f5f99](https://gitlab.com/grindless/ffxiv-glasswork/-/commit/80f5f9976be961a714e1c9e7047dc18ad8baeb8b)，內容相同。設定 → 顯示 → 液態玻璃獨立控制原生材質與元件，不限制配色或日夜切換。「流光」加「主題原色」直接使用原版 Liquid Look；其他配色保留色票並套用 Liquid 材質。玻璃的實際效果取決於遊戲場景、用戶端渲染器和減少動態效果設定；渲染器無法執行玻璃時由上游自動降級。

原版玻璃模式的側欄、主內容、狀態／判定卡、小型控制與設定分頁會沿用同一次視窗折射，不在每張卡片重複擷取。品牌圖內嵌於插件組件；安裝清單圖示仍由版號專屬 URL 提供。

循環仍需由玩家先進入 PvE 戰鬥，再手動啟動。坦克的公共冷卻計時不受單一技能開關影響；實際施放仍遵守各職業的技能開關。用騎士驗收時，可先關閉「快速劍」並選群怪，在附近木人手動開戰後啟動，確認仍能施放允許的群體技能，並且不會施放已停用的快速劍。國際服實機仍待確認。

所有職業共用 PvE 目標的起始與持續判定。若戰鬥 NPC 沒有敵意旗標，只有遊戲明確將它分為敵方目標才通過；不依名稱辨識，也不影響 PvP、隊友、死亡或不可選取目標的限制。
