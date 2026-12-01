## RotationSolverReborn-inspired clean-room validation (2026-12-01)
- [x] Review upstream LGPL-3.0 license identification, directory layout, job/engine/game-data/IPC separation and contrast with Xaiver's read-only policy.
- [x] Publish independently authored architecture mapping and explicit gates in [ROTATIONSOLVERREBORN_ALIGNMENT.md](ROTATIONSOLVERREBORN_ALIGNMENT.md).
- [x] Merge PR #26's MCH level-zero candidate quarantine after CI checks.
- [ ] Re-run manually dispatched Global MCH Data Intake on merged main; confirm both candidate manifests upload and review all level-zero rows.
- [ ] Validate current Global patch, data source terms, individual MCH Action/Status identities and adjusted action behavior; do not auto-approve candidate IDs.
- [ ] Verify Global Dalamud API15 public read-only contracts for cooldowns, charges, statuses, target count, GCD and action adjustment before runtime guidance.
- [ ] Test MCH single-target/AoE/Overheat, charge recovery, heat/battery limits and level sync with reviewed fixtures.
- [ ] Manual in-game acceptance of read-only MCH guidance; other jobs remain prototypes until their own fixtures and acceptance gates pass.

# Xaiver Roadmap

## P0 — Foundation
- [x] Review six public repositories and their roles.
- [x] Record license/provenance constraints.
- [x] Implement host-neutral resolver pipeline.
- [x] Add clean-room 21-job Xaiver catalog and duplicate-safe resolver registry.
- [x] Add deterministic tests for catalog integrity, empty implementation state, synthetic registration and resolution.
- [x] Add a clean-room priority evaluator with combat, status, toggle, action-readiness and GCD predicates.
- [x] Add strict combat snapshot validation and synthetic test fixtures.
- [x] Add tests for target/player statuses, in-combat/out-of-combat rules and malformed snapshots.
- [x] Add ordered per-rule explainability traces for priority evaluation.
- [x] Extend host-neutral snapshots and rules with generic HP, target range, resource and gauge predicates.
- [x] Add deterministic named-scenario runner with expected-action assertions and regression traces.
- [x] Gate job profile registration on passing job-matched regression scenarios; report prototype status separately from production availability.
- [x] Add a strict, versioned JSON profile document loader with schema, rule, action-snapshot and scenario validation.
- [x] Publish a JSON Schema for editor-side profile validation.
- [x] Add deterministic smoke test and virtual clock.
- [x] Add browser timeline editor and JSON schemas.
- [x] Run .NET 10 and Node.js CI smoke tests.
- [ ] Re-establish hosted CI runner allocation and verify all required jobs; see [CI_RUNNER_DIAGNOSTICS.md](CI_RUNNER_DIAGNOSTICS.md).

## P1 — Timeline Lab
- [x] Multiple category lanes, zoom and horizontal pan.
- [x] Drag to move and resize event blocks.
- [x] Event inspector, delete, undo/redo.
- [x] Strict JSON import validation and export.
- [x] Keyboard editing and accessible status/focus affordances.
- [x] Automated Node.js test coverage.
- [x] Loopback-only timeline server, read-only HTTP methods, path containment and security headers.
- [x] Double-click Windows launcher for the local timeline editor.

## P2 — Offline simulator
- [x] Stable event queue and deterministic state transitions.
- [x] Sequential action charge consumption/recovery.
- [x] GCD readiness query.
- [x] Refresh-safe status expiry.
- [x] Explainable resolver trace.
- [x] Deterministic smoke coverage for core transitions.
- [x] Strict timeline JSON loader with schema/version, category, duplicate-id and duration-boundary validation.
- [x] Deterministic timeline start/end occurrence orchestration with stable same-time ordering.
- [x] Deterministic scenario summary with category counts and JSON/CSV occurrence exports.
- [x] Explicit timeline bindings for synthetic action use, status application and GCD windows.
- [x] Per-boundary before/after state snapshots and applied/rejected effect counts.
- [x] Full simulation trace export in JSON and CSV, including action charges, status stacks and GCD readiness before/after each boundary.
- [x] Full before/after state-diff reports with ordered multi-effect sequences per timeline event.

## P3 — Spatial analysis
- [x] Circle, rectangle, donut, cone and polygon geometry contracts.
- [x] Point containment and signed clearance.
- [x] Synthetic arena safe-zone scoring.
- [x] Offline A* grid path preview.
- [x] Synthetic geometry/path smoke tests.
- [x] Constant-velocity moving-circle prediction and time-specific safe-zone scoring.
- [x] Discrete time-expanded A* route planning with waiting steps and continuous collision checks against constant-velocity moving circles.
- [x] Piecewise-linear moving-circle trajectories with timestamp validation, interpolation and endpoint clamping.
- [ ] Curved/nonlinear hazard models and arena-specific fixtures.

## P4 — Host adapter feasibility
- [x] Review API15 SDK package target and compile-time-only scope.
- [x] Audit official public ACR documentation, SDK branch/package version drift and regional client compatibility; document blockers.
- [x] Review public documentation coverage and record missing host contracts.
- [x] Review the official PromeRotation organization, SDK package targets, RotationTemplate architecture and map their concepts to Xaiver; see [official-project alignment](PROMEROTATION_OFFICIAL_ALIGNMENT.md).
- [ ] Obtain a supported Global/international-client SDK target or maintainer confirmation; CN/CNGL API15 and TC API13 packages do not establish Global API15 compatibility.
- [x] Add an independently authored, read-only Dalamud API 15 plugin shell using the public SamplePlugin lifecycle/service-injection pattern.
- [x] Add a dedicated Windows CI build against provisioned Dalamud development files.
- [ ] Obtain verified plugin lifecycle/ACR entry-point contracts and permission model.
- [x] Define a host-neutral read-only snapshot source contract with freshness and validation guard.
- [ ] Build a host-specific read-only adapter only after the blockers in [ADAPTER_BLOCKERS.md](ADAPTER_BLOCKERS.md) and [PROMEROTATION_API15_COMPATIBILITY.md](PROMEROTATION_API15_COMPATIBILITY.md) are resolved.
- [ ] Compatibility tests in an approved Windows/API15 host environment.
- [ ] Do not add live action submission without explicit legal/technical approval.

## P5 — Extension ecosystem
- [x] Independent extension manifest schema and metadata validator.
- [x] Semantic version, safe relative assembly path, HTTPS source, SHA-256 and permission allow-list checks.
- [x] Local artifact SHA-256 verification with path traversal/reparse-point rejection.
- [x] Caller-supplied license compatibility allow-list; verification never loads or executes the artifact.
- [ ] Cryptographic publisher signatures and trusted-key distribution.
- [ ] Optional local extension loading only after a separate threat-model review; no loader is currently implemented.

## P6 — MirukuACR / default ACR integration
- [x] Review MirukuACR public README, project configuration, release workflow and repository tree metadata.
- [x] Record job-list discrepancies and contributor attribution.
- [x] Record missing upstream license and prohibit source/binary copying pending permission.
- [x] Rename the read-only Dalamud preview identity and command to Xaiver.
- [ ] Obtain written redistribution permission or an independent feature specification.
- [x] Audit the public PromeRotation API15 ACR documentation and record that the ACR category remains a skeleton without finalized signatures.
- [ ] Verify a versioned PromeRotation ACR registration contract and SDK terms for the intended client distribution.
- [ ] Implement independent synthetic host fixtures and rotation primitives (no live game integration).
- [ ] Implement and test job rotations only after independent specifications and regression scenarios are authored.
- [x] Author an independent MCH default behavior specification; keep executable activation gated on verified action data and regression coverage.
- [x] Implement and smoke-test a host-neutral MCH semantic intent planner; live action mapping remains gated on verified patch-specific data.
- [x] Record official Global Overheat charge-recast effects and a fail-closed event/cooldown adapter contract in [MCH_CHARGE_RECAST_INTERACTIONS.md](MCH_CHARGE_RECAST_INTERACTIONS.md).
- [x] Implement a host-neutral, fail-closed MCH Overheat cooldown ledger with explicit confirmed-execution events, level-adjusted charge-pair mapping, horizon projection, and synthetic regression tests.
- [x] Feed validated charge counts and charge-cap state from the cooldown ledger into the MCH planner; suppress planning when the level-adjusted action family is ambiguous.
- [x] Compose Heat/Battery projection, confirmed Overheat cooldown events, charge readiness, and Wildfire timing at one shared planner horizon with fail-closed behavior.
- [x] Set `XaiverBuiltIn` as the persisted default provider selection and surface it in the read-only status/settings UI; this does not claim that job rotations or host registration are available.
- [x] Add source-attributed action-data metadata validation for HTTPS source, UTC retrieval time, patch, client distribution, terms, SHA-256, job/action uniqueness and provenance references.
- [ ] Populate the catalog only with independently verified, patch-specific public game data before authoring real job profiles.
- [x] Document the independent JSON profile format and synthetic-only example.
- [ ] Verify the public API15 ACR entry point and registration lifecycle before host integration.

See [Xaiver ACR clean-room architecture](XAIVER_ACR_ARCHITECTURE.md).

## Product policy
- [x] No product-owned activation code, license key, OTP, or account login.
- [x] Core features designed for local-first/offline use.
- [x] No required telemetry or online entitlement checks.
- [ ] Optional network features, if ever added, must be opt-in and non-blocking.


## P6 — MCH resource projection
- [x] Add a host-neutral Heat/Battery event ledger with sequence and timestamp validation.
- [x] Add authoritative snapshot reconciliation and stale-event rejection.
- [x] Add atomic projection through a caller-selected horizon using explicit events only.
- [x] Add deterministic tests for successful projection, invalid input, ordering, rollback and horizon limits.
- [ ] Connect the ledger to verified live resource observations after approved adapter contracts are available.


## P7 — MCH forecast-driven and time-aware decisions
- [x] Compose explicit Heat/Battery event projection with semantic planner evaluation.
- [x] Fail closed when resource projection is invalid; return no action plan.
- [x] Add caller-supplied burst-window start/end and target-validity gating for Wildfire.
- [x] Add synthetic tests for projected Heat threshold decisions and invalid projection suppression.
- [x] Add synthetic tests for Wildfire before/inside burst window and insufficient target lifetime.
- [x] Return primary and secondary oGCD candidates when the supplied weave budget allows one or two slots.
- [x] Verify oGCD priority fallback and that output is capped at the two highest-priority candidates.
- [x] Combine projected Heat/Battery evaluation with time-aware Wildfire burst-window and target-lifetime gating.
- [ ] Replace synthetic resource deltas with reviewed Global game-data/event fixtures after data and terms review.
- [ ] Supply burst-window and target-lifetime values from an approved, read-only host snapshot source.
