# PromeRotation-Rebuilt

Independent clean-room research and rebuild project based on publicly observable concepts in the PromeRotation ecosystem.

> Not affiliated with or endorsed by PromeRotation maintainers or Square Enix. This project does not include upstream source, proprietary binaries, game packet decoders, injection, anti-cheat bypasses, or live game-control code.

## Status

This repository is an independently implemented offline prototype with:
- Host-neutral C# rotation resolver pipeline and explainable decision traces.
- Deterministic simulation clock, event queue, sequential action-charge recovery, GCD readiness and refresh-safe status expiry.
- Validated timeline JSON loading, deterministic start/end occurrence orchestration, ordered multiple action/status/GCD simulation bindings per timeline event, per-boundary state-diff traces, and JSON/CSV exports for both scenario timelines and full simulation-state reports.
- Independent 2D geometry contracts (circle, rectangle, donut, cone and polygon), static safe-zone scoring, constant-velocity moving-circle prediction, future safe-zone preview, static A* grid routing, and discrete time-expanded A* routing with continuous relative-motion collision checks, constant-velocity hazards and piecewise-linear waypoint trajectories.
- Browser timeline editor with lanes, zoom, pan, drag/resize, keyboard controls, undo/redo and strict JSON import/export validation.
- Versioned JSON schemas, CI smoke tests and upstream license/provenance review.

It is **not** an ACR-compatible or game-loadable plugin. There is no live game adapter, job rotation pack, game data integration, or live action submission. Those require separate SDK/license/host-rule review and compatibility testing.

## Build and test

Requires .NET 10 SDK and Node.js 20+.

On Windows, run the verification script from the repository root:

```powershell
.\scripts\verify.ps1
```

Or run the checks directly:

```powershell
dotnet run --project tests/RotationEngine.SmokeTests
node --test web/tests/*.test.mjs
```

Start the local timeline editor on Windows by double-clicking `scripts/start-timeline.cmd` (opens the browser automatically), or run the PowerShell launcher:

```powershell
.\scripts\start-timeline.ps1
```

Or run `node web/server.mjs` directly. Then open `http://127.0.0.1:4173`.

## Structure

- `src/RotationEngine`: immutable snapshots, resolver pipeline and trace.
- `src/Simulation`: deterministic event queue, virtual clock and combat-state primitives.
- `src/Spatial`: geometry, safe-zone scoring and offline path preview.
- `src/Extensions`: strict extension-manifest metadata validation plus local artifact SHA-256 and caller-defined license-allow-list verification; no assembly loading.
- `web`: local timeline editor.
- `schemas`: versioned JSON contracts.
- `docs`: architecture, roadmap, authentication and provenance policy.

## Authentication and privacy

PromeRotation-Rebuilt does not require its own activation code, license key, OTP, or account login. Core features are local-first. Host/platform permissions remain respected. See [Authentication Policy](docs/AUTHENTICATION_POLICY.md).

## Safety and scope

- Clean-room implementation; no unlicensed source, binaries, fixtures or assets copied.
- No game-memory access, packet interception, injection, anti-cheat evasion or unattended gameplay automation.
- Spatial and route features are offline previews only; they do not issue movement commands.
- Live host integration is intentionally not included until SDK terms, host permissions and game rules are reviewed.

Original code is licensed under MIT. This does not relicense upstream or third-party material. See `docs/UPSTREAM_REVIEW.md`.
