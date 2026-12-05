# XaiverRotation: install and build

XaiverRotation is an independent Dalamud API 15 plugin. It covers all 21 standard combat jobs for PvE; PvP job reference is read-only and limited jobs are not supported. The in-game interface is Traditional Chinese.

## Install and update

1. Open `/xlsettings` → **Experimental → Custom Plugin Repositories** and add:
   ```text
   https://raw.githubusercontent.com/Xeagate/XaiverRotation/plugin-dist/repo.json
   ```
2. Open `/xlplugins`, search for **XaiverRotation**, and install it. Use the same window for future updates.
3. If you had a local development DLL enabled, disable that entry first to avoid loading two copies.

[Published version, source commit and checksum](https://github.com/Xeagate/XaiverRotation/blob/plugin-dist/latest.json) · [API 15 build history](https://github.com/Xeagate/XaiverRotation/actions)

## Local development installation

Use the packaged `XaiverRotation/latest.zip` from the **XaiverRotation-Dalamud-API15** CI artifact, not the outer artifact archive. Extract to a dedicated folder and keep the DLL, manifest, dependencies and license notices together. Add `XaiverRotation.dll` in `/xlsettings` → **Experimental → Dev Plugin Locations**, then enable it through `/xlplugins` → **Dev Tools → Installed Dev Plugins**.

## Controls

- `/xaiver` opens the main window; `/xaiver start`, `/xaiver stop` and `/xaiver toggle` operate on the same PvE controller.
- Manual selection follows the player's target. Auto mode ranks eligible already-engaged enemies without replacing the player's target. The rotation does not initiate combat or move the character.
- `/xaiver control` opens compact controls, `/xaiver hud` toggles the action display and `/xaiver timeline` opens the [time plan and combat record](XAIVER_TIMELINE_RUNTIME.md).
- In **設定 → 通用**, practice mode shows suggestions without submitting actions. In **設定 → 顯示**, turn the liquid-glass material on or off independently of the color theme.
- The PvP job reference reads data only. Neither live PvE rotation nor practice suggestions are sent in PvP.

## Build and acceptance

Use .NET 10 and the installed API 15 development references:

```text
dotnet run --project tests/RotationEngine.SmokeTests
python -m unittest discover -s tests/distribution
node --test web/tests/*.test.mjs
dotnet build src/DalamudPlugin/XaiverRotation.Dalamud.csproj -c Release
```

See the [Xaiver developer manual](reference/XAIVER_DEVELOPER_MANUAL_ZH_TW.md) for runtime boundaries and per-job regression criteria. Verify client load, actual actions, level sync, target changes and encounter transitions in game; a successful CI build is not a Global in-game acceptance result. Vendored license and attribution notices are shipped with the package.
