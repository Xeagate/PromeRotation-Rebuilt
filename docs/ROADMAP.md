# Roadmap

## P0 — Foundation
- [x] Review six public repositories and their roles.
- [x] Record license/provenance constraints.
- [x] Implement host-neutral resolver pipeline.
- [x] Add deterministic smoke test and virtual clock.
- [x] Add browser timeline editor prototype and JSON schema.
- [ ] Run .NET build with .NET 10 SDK.

## P1 — Timeline editor
- [x] Multiple category lanes and zoom.
- [x] Drag to move and resize handles.
- [x] Event inspector, delete, undo/redo.
- [x] JSON import validation and export.
- [ ] Keyboard accessibility, pan controls and automated browser tests.

## P2 — Offline simulator
- [x] Stable event queue and deterministic state transitions.
- [x] Charge recovery, GCD readiness and refresh-safe status expiry model.
- [ ] Resolver trace and deterministic reports.

## P3 — Spatial analysis
- [ ] Geometry contracts and collision queries.
- [ ] Synthetic arena generator and safe-zone scoring.
- [ ] Offline path preview only.

## P4 — Host adapter feasibility
- [ ] Confirm SDK terms and host/game rules.
- [ ] Implement read-only adapter behind a feature boundary.
- [ ] Compatibility tests against supported public API.

## P5 — Extension ecosystem
- [ ] Independent extension manifest and registry schema.
- [ ] Provenance, checksum and license validation workflow.

## Product policy
- [x] No product-owned plugin activation code, license key, OTP, or account login.
- [x] Core features designed for local-first/offline use.
- [ ] Optional network features, if ever added, must be opt-in and non-blocking.
