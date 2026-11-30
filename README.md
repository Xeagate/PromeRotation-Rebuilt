# XaiverRotation

Independent clean-room offline rotation engine, ACR research and timeline preview project. The Dalamud preview is branded **XaiverRotation**.

> Not affiliated with or endorsed by PromeRotation maintainers or Square Enix. This project does not include upstream source, proprietary binaries, game packet decoders, injection, anti-cheat bypasses, or live game-control code.

## Try the MCH decision test bench

A new interactive, offline test bench is available for inspecting Xaiver's current Machinist decision policy:

- Windows launcher: double-click [scripts/start-mch-testbench.cmd](scripts/start-mch-testbench.cmd)
- Or run from the repository root: `dotnet run --project tools/MchTestBench`
- Requires the .NET 10 SDK.
- Includes single-target, 3+ target AoE, Overheat continuation, and custom-state scenarios.
- Prints GCD intent, up to two oGCD candidates, Reassemble target, and decision reasons.

This test bench calls the repository's C# `XaiverMachinistPlanner` directly; it is not a separate mock implementation. It is an offline semantic test only: it does not connect to FFXIV, read game memory, resolve live action IDs, register an ACR, or submit actions.

## Status

This repository is an independently implemented offline prototype with:
- Host-neutral C# rotation resolver pipeline and explainable decision traces, with a read-only snapshot-source boundary that validates snapshot shape and freshness. A shared final readiness gate checks unlock/usability, cooldowns, remaining charges and GCD windows before accepting an action.
- Strict, versioned JSON profile documents with regression-gated registration; the included profile example uses synthetic IDs only.
- Independent Xaiver ACR foundation: canonical 21-job catalog, duplicate-safe resolver registry, validated combat snapshots (HP, range, resources and job gauge), deterministic synthetic fixtures, priority rules for combat/status/toggle/action/GCD/resource predicates, per-rule explainable evaluation traces, a deterministic scenario runner for profile regression suites, and profile registration gated by passing scenarios (Prototype status only). Job rotations remain explicitly unimplemented until independently specified and tested.
- Deterministic simulation clock, event queue, sequential action-charge recovery, GCD readiness and refresh-safe status expiry.
- Validated timeline JSON loading, deterministic start/end occurrence orchestration, ordered multiple action/status/GCD simulation bindings per timeline event, per-boundary state-diff traces, and JSON/CSV exports for both scenario timelines and full simulation-state reports.
- Independent 2D geometry contracts (circle, rectangle, donut, cone and polygon), static safe-zone scoring, constant-velocity moving-circle prediction, future safe-zone preview, static A* grid routing, and discrete time-expanded A* routing with continuous relative-motion collision checks, constant-velocity hazards and piecewise-linear waypoint trajectories.
- Browser timeline editor with lanes, zoom, pan, drag/resize, keyboard controls, undo/redo and strict JSON import/export validation.
- A read-only Dalamud API 15 plugin shell branded **XaiverRotation**, with the `/xaiver` command, status/settings windows, `XaiverBuiltIn` as the default provider selection, SDK-based manifest metadata and a dedicated Windows build job. The UI explicitly distinguishes provider selection from actual job coverage; the shell does not register an ACR or submit actions.

It now includes a **loadable, read-only Dalamud API 15 shell named Xaiver**, but it is **not yet an ACR-compatible rotation plugin**. The shell exposes a status window and `/xaiver` command only. There is no live combat snapshot adapter, ACR registration, job rotation pack, game data integration, or live action submission. Those require separate host-contract, SDK/license/host-rule review and compatibility testing.

## Build and test

Requires .NET 10 SDK and Node.js 20+. Building the Dalamud shell additionally requires the Dalamud API 15 development files; see [Dalamud plugin notes](docs/DALAMUD_PLUGIN.md).

On Windows, run the verification script from the repository root:

```powershell
.\\scripts\\verify.ps1
```

Or run the checks directly:

```powershell
dotnet run --project tests/RotationEngine.SmokeTests
node --test web/tests/*.test.mjs
```

Start the local timeline editor on Windows by double-clicking `scripts/start-timeline.cmd` (opens the browser automatically), or run the PowerShell launcher:

```powershell
.\\scripts\\start-timeline.ps1
```

Or run `node web/server.mjs` directly. Then open `http://127.0.0.1:4173`.

## Structure

- `src/RotationEngine`: immutable snapshots, resolver pipeline and trace.
- `src/Simulation`: deterministic event queue, virtual clock and combat-state primitives.
- `src/Spatial`: geometry, safe-zone scoring and offline path preview.
- `src/Extensions`: strict extension-manifest metadata validation plus local artifact SHA-256 and caller-defined license-allow-list verification; no assembly loading.
- `src/DalamudPlugin`: read-only Xaiver Dalamud API 15 plugin shell and status UI.
- `tools/MchTestBench`: interactive offline MCH decision test bench.
- `web`: local timeline editor.
- `schemas`: versioned JSON contracts.
- `docs`: architecture, roadmap, authentication, provenance policy, [profile format](docs/XAIVER_PROFILE_FORMAT.md), [Dalamud plugin notes](docs/DALAMUD_PLUGIN.md), [API15 compatibility audit](docs/PROMEROTATION_API15_COMPATIBILITY.md), [official ACR workflow mapping](docs/PROMEROTATION_ACR_WORKFLOW.md), [official project alignment](docs/PROMEROTATION_OFFICIAL_ALIGNMENT.md) and [MirukuACR research/integration decision](docs/MIRUKU_ACR_REVIEW.md).

## Authentication and privacy

Xaiver does not require its own activation code, license key, OTP, or account login. Core features are local-first. Host/platform permissions remain respected. See [Authentication Policy](docs/AUTHENTICATION_POLICY.md).

## Safety and scope

- Clean-room implementation; no unlicensed source, binaries, fixtures or assets copied.
- No game-memory access, packet interception, injection, anti-cheat evasion or unattended gameplay automation.
- Spatial and route features are offline previews only; they do not issue movement commands.
- Live host integration is intentionally not included until SDK terms, host permissions and game rules are reviewed.

Original code is licensed under MIT. This does not relicense upstream or third-party material. See `docs/UPSTREAM_REVIEW.md`.
