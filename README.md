# XaiverRotation

XaiverRotation is a standalone Final Fantasy XIV plugin for **Dalamud API 15**. It covers **all 21 standard combat jobs** with built-in PvE rotation logic, per-job presets, and individual action toggles. The in-game interface remains in Traditional Chinese. The rotation engine does not run in PvP. A separate read-only PvP job and action reference covers the same 21 jobs. Limited jobs are not supported.

**Verification status:** The API 15 build and offline regression tests have passed. Real rotations, openers, and encounter transitions still need in-game verification on the Global client.

## Supported jobs

| Role | Jobs |
| --- | --- |
| Tank (4) | Paladin (PLD), Warrior (WAR), Dark Knight (DRK), Gunbreaker (GNB) |
| Healer (4) | White Mage (WHM), Scholar (SCH), Astrologian (AST), Sage (SGE) |
| Melee DPS (6) | Monk (MNK), Dragoon (DRG), Ninja (NIN), Samurai (SAM), Reaper (RPR), Viper (VPR) |
| Physical ranged DPS (3) | Bard (BRD), Machinist (MCH), Dancer (DNC) |
| Magical ranged DPS (4) | Black Mage (BLM), Summoner (SMN), Red Mage (RDM), Pictomancer (PCT) |

See the [21-job review and in-game test checklist](docs/RSR_PVE_AUDIT_076.md) for known verification gaps.

## Install and update in game

1. Open `/xlsettings`. Under **Experimental → Custom Plugin Repositories**, add and save this URL:

   ```text
   https://raw.githubusercontent.com/Xeagate/XaiverRotation/plugin-dist/repo.json
   ```
2. Open `/xlplugins`, search for **XaiverRotation**, and install it.
3. Use the same window for updates. You do not need to replace the ZIP manually.

[Current release and build record](https://github.com/Xeagate/XaiverRotation/blob/plugin-dist/latest.json) · [Installation and build guide](docs/DALAMUD_PLUGIN.md)

## In-game controls

| Command or setting | Purpose |
| --- | --- |
| `/xaiver` | Open the main window. Choose job presets, single-target or AoE mode, and individual action toggles. |
| `/xaiver toggle` | Toggle the rotation. Manual targeting follows your selected target; Auto selects an eligible enemy already in combat. Selecting a mode out of combat does not initiate combat. |
| `/xaiver control`, `/xaiver float` | Open the compact control panel or toggle the floating controls. |
| `/xaiver hotkeys` | Open the hotbar macro page, with Start and Stop controls and copyable commands. |
| `/xaiver hud` | Toggle the action HUD. It does not start the rotation. |
| `/xaiver timeline` | Open timeline planning, opener preview, and the combat log. Supported Prome and Xaiver imports display encounter cues; skill nodes do not cast actions. |
| **PvP Job Reference** | Browse client-tagged PvP actions by job. This reference never picks targets or submits actions. |
| **Settings → General** | Enable practice mode (suggestions only) or configure automatic True North for melee positionals. |
| **Settings → Display** | Choose the color scheme and Liquid Glass appearance independently. |
| **Settings → Bard Song Timings** | Configure how long to stay in each of the three songs before switching. |

## Development and offline tools

- **Development architecture:** [XaiverRotation developer manual (Traditional Chinese)](docs/reference/XAIVER_DEVELOPER_MANUAL_ZH_TW.md) · [Development architecture](docs/XAIVER_ACR_ARCHITECTURE.md) · [Timeline compatibility](docs/PROME_TIMELINE_RUNTIME.md) · [PvP architecture](docs/PVP_ARCHITECTURE.md) · [Job profile format](docs/XAIVER_PROFILE_FORMAT.md).
- **Offline timeline editor:** Run [start-timeline.cmd](scripts/start-timeline.cmd) on Windows, or run `node web/server.mjs` and open [the local editor](http://127.0.0.1:4173).
- **Machinist test bench:** Run [start-mch-testbench.cmd](scripts/start-mch-testbench.cmd) or `dotnet run --project tools/MchTestBench` to replay Machinist burst and resource scenarios. This is a dedicated test tool, not the scope of the plugin.
- **Build and regression:** Use the .NET 10 SDK and [Dalamud API 15 setup](docs/DALAMUD_PLUGIN.md). On Windows, run `.\scripts\verify.ps1`. See [GitHub Actions](https://github.com/Xeagate/XaiverRotation/actions) for checks.

XaiverRotation is not affiliated with Square Enix or PromeRotation and does not require the PromeRotation host. Original project code is MIT-licensed; third-party materials and dependencies retain their own terms.
