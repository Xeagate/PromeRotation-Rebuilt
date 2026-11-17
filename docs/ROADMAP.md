# Roadmap

## P0 — Foundation
- [x] Review six public repositories and their roles.
- [x] Record license/provenance constraints.
- [x] Implement host-neutral resolver pipeline.
- [x] Add deterministic smoke test and virtual clock.
- [x] Add browser timeline editor and JSON schemas.
- [x] Run .NET 10 and Node.js CI smoke tests.

## P1 — Timeline Lab
- [x] Multiple category lanes, zoom and horizontal pan.
- [x] Drag to move and resize event blocks.
- [x] Event inspector, delete, undo/redo.
- [x] Strict JSON import validation and export.
- [x] Keyboard editing and accessible status/focus affordances.
- [x] Automated Node.js test coverage.

## P2 — Offline simulator
- [x] Stable event queue and deterministic state transitions.
- [x] Sequential action charge consumption/recovery.
- [x] GCD readiness query.
- [x] Refresh-safe status expiry.
- [x] Explainable resolver trace.
- [x] Deterministic smoke coverage for core transitions.
- [ ] Full timeline-to-combat event orchestration and richer reports.

## P3 — Spatial analysis
- [x] Circle, rectangle, donut, cone and polygon geometry contracts.
- [x] Point containment and signed clearance.
- [x] Synthetic arena safe-zone scoring.
- [x] Offline A* grid path preview.
- [x] Synthetic geometry/path smoke tests.
- [ ] More sophisticated moving hazards and arena-specific fixtures.

## P4 — Host adapter feasibility
- [ ] Confirm SDK terms and host/game rules.
- [ ] Design optional read-only adapter behind a feature boundary.
- [ ] Compatibility tests against supported public API.
- [ ] Do not add live action submission without explicit legal/technical approval.

## P5 — Extension ecosystem
- [x] Independent extension manifest schema and metadata validator.
- [x] Semantic version, safe relative assembly path, HTTPS source, SHA-256 and permission allow-list checks.
- [ ] Signed provenance and license compatibility workflow.
- [ ] Optional local extension loading only after a separate threat-model review; no loader is currently implemented.

## Product policy
- [x] No product-owned activation code, license key, OTP, or account login.
- [x] Core features designed for local-first/offline use.
- [x] No required telemetry or online entitlement checks.
- [ ] Optional network features, if ever added, must be opt-in and non-blocking.
