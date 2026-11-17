# PromeRotation-Rebuilt

Independent clean-room research and rebuild project based on publicly observable concepts in the PromeRotation ecosystem.

> Not affiliated with or endorsed by PromeRotation maintainers or Square Enix. This project does not include upstream source, proprietary binaries, game packet decoders, injection, anti-cheat bypasses, or live game-control code.

## Status: P0 foundation

- Host-neutral C# rotation decision pipeline.
- Deterministic resolver smoke test.
- Browser timeline editor prototype with JSON import/export.
- Independent timeline and extension-manifest schemas.
- Upstream license/provenance review and roadmap.

This is not yet a compatible ACR plugin. Any future host adapter requires a separate review of public API permissions, SDK terms, and game/host rules.

## Build

Requires .NET 10 SDK and Node.js 20+.

```powershell
dotnet run --project tests/RotationEngine.SmokeTests
node --test web/tests/*.test.mjs
```

## Structure

- `src/RotationEngine`: immutable snapshot contracts and resolver pipeline.
- `src/Simulation`: deterministic virtual clock.
- `web`: independent timeline editor.
- `schemas`: versioned JSON contracts.
- `docs`: architecture, roadmap and provenance review.

## Authentication and privacy

PromeRotation-Rebuilt does not require its own activation code, license key, OTP, or account login. Core features are local-first; host/platform permissions remain respected. See [Authentication Policy](docs/AUTHENTICATION_POLICY.md).

## Principles

1. Clean-room implementation; no unlicensed source or assets copied.
2. Host separation; core engine consumes immutable snapshots.
3. Explainable decisions and deterministic simulation.
4. Explicit dependency provenance and license review.
5. No memory injection, packet interception, anti-cheat evasion, or unattended live-game automation.

Original code is licensed under MIT. This does not relicense upstream or third-party material. See `docs/UPSTREAM_REVIEW.md`.
