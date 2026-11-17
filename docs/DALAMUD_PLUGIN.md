# Xaiver Dalamud API 15 plugin shell

This repository now contains an independently authored, read-only Xaiver Dalamud plugin shell at `src/DalamudPlugin`.

## What it does

- Targets the Dalamud API 15 SDK using `Dalamud.NET.Sdk/15.0.0`.
- Implements the public `IDalamudPlugin` lifecycle.
- Uses Dalamud service injection for the plugin interface, command manager and plugin log.
- Registers and removes the `/xaiver` command.
- Registers and removes the main UI draw callback.
- Exposes a settings window through Dalamud's configuration UI entry point.
- Persists the user's advanced-diagnostics display preference using the plugin configuration store.
- Links the host-neutral `RotationEngine` project.
- Declares plugin metadata in the project file so the SDK/packaging targets can produce release metadata and distribution output.

## What it deliberately does not do

- It does not register an ACR or rotation resolver with a proprietary host API.
- It does not collect live combat state or map game data into `CombatSnapshot`.
- It does not submit actions, move the player, inspect process memory, intercept packets, inject code, or bypass anti-cheat.
- It does not add an activation code, license key, OTP, account login, entitlement check, or telemetry.

The UI explicitly reports that the host snapshot and ACR registration are not connected. The settings window can show or hide advanced diagnostics; this preference is persisted locally. This is a loadable integration shell, not a completed rotation plugin.

## Build

The build follows the public SamplePlugin API 15 workflow:

1. Install the .NET 10 SDK.
2. Install XIVLauncher/Dalamud and launch once, or provision the Dalamud development files in the standard development directory.
3. Build in Release mode:

```powershell
dotnet build src/DalamudPlugin/PromeRotation.Rebuilt.Dalamud.csproj --configuration Release
```

The API 15 SDK uses the Dalamud MSBuild SDK and its packaging targets. In the current CI build, release output is verified under `bin/Release`, including `Xaiver.Dalamud.dll`, the generated `Xaiver.Dalamud.json` manifest and `Xaiver.Dalamud/latest.zip`.

## Local development install

The API 15 CI workflow proves the shell compiles and packages; it does not prove it has been loaded inside a running game client. For a local development load, follow the public SamplePlugin procedure:

1. Build the project in Release mode and locate the generated plugin DLL and its adjacent manifest in the SDK output directory.
2. Start the intended XIVLauncher/Dalamud client once so its development settings are initialized.
3. Open Dalamud settings with `/xlsettings`, then add the full plugin DLL path under **Experimental → Dev Plugin Locations**.
4. Open the plugin installer with `/xlplugins`, then use **Dev Tools → Installed Dev Plugins** to enable Xaiver.
5. Use `/xaiver` to open the read-only status panel. Open the Dalamud configuration UI to change the advanced-diagnostics preference.

The Dev Plugin Locations entry is retained by Dalamud; it does not require copying the plugin into the official plugin repository. Menu labels may vary by client build.

**Important:** CI packaging is not an in-game compatibility test. Xaiver has not yet been verified against the user's intended Taiwan client or registered with PromeRotation as an ACR.

## AI-assisted development and publishing

The Dalamud developer documentation requires plugin authors to review its AI Usage Policy. This repository has been developed with substantial AI assistance. Before any official repository submission, a human maintainer must understand, review, personally test and be able to explain the implementation, verify licensing, and write the required AI-use disclosure and pull request description. The policy says Copilot- and Auto-level submissions are reviewed at the maintainers' discretion, and entirely AI-generated plugins with no meaningful human involvement are automatically rejected. Do not submit this repository until those requirements are genuinely met.

## Upstream references and licensing

- [DalamudPackager](https://github.com/goatcorp/DalamudPackager) documents manifest generation and ZIP packaging.
- [SamplePlugin](https://github.com/goatcorp/SamplePlugin) documents the public plugin lifecycle, service injection, command registration, UI callback and disposal patterns.
- SamplePlugin is licensed AGPL-3.0. This project does not copy its source files; the shell is independently authored against public API usage.
- DalamudPackager is separately licensed (EUPL-1.2 in the reviewed repository metadata). It is consumed through the SDK/build toolchain rather than copied into this repository.

See [ADAPTER_BLOCKERS.md](ADAPTER_BLOCKERS.md) for the remaining host integration requirements.
