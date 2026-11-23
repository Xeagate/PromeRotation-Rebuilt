# Xaiver ACR — Clean-room architecture

## Goal

Build a first-party, host-neutral rotation system from independently authored contracts and tests. This project does not derive implementation from MirukuACR source, binaries, private symbols or undocumented SDK behavior.

## Current implementation

- `XaiverAcrRegistry` owns a canonical 21-job catalog.
- Job definitions expose a stable abbreviation, display name, role and explicit implementation state.
- Resolver registration is keyed by job abbreviation, rejects unknown jobs and duplicate registrations, and accepts only host-neutral `RotationContext` input. Registry output is checked against snapshot unlock, usability, cooldown and GCD state before a use-action decision is returned.
- `XaiverPriorityRotation` evaluates deterministic priority rules against snapshot action availability (including remaining charges), cooldown/GCD readiness, player/target status requirements, forbidden statuses, in-combat/out-of-combat modes, HP/range/resource/gauge thresholds and user toggles. `EvaluateDetailed` returns the decision and ordered rejection/selection explanations for every visited rule.
- `XaiverActionReadiness` is the shared final action gate for resolver pipelines: it rejects absent, locked, unusable, cooling-down, charge-depleted, malformed-charge and GCD-blocked actions. The pipeline records the rejection reason and continues to the next candidate, allowing an eligible oGCD fallback while the GCD is active.
- `ResolverPipeline` validates the complete immutable snapshot before invoking any resolver. Malformed snapshots return a structured `NoAction` result and a validation trace; individual resolvers cannot observe invalid combat data.
- `XaiverSnapshotValidator` rejects malformed timestamps, invalid cooldown/GCD values, mismatched action IDs, impossible charge counts, invalid status collections, out-of-range HP percentages, invalid target distance and non-finite resource/gauge values before resolver evaluation.
- `XaiverProfileDocumentLoader` accepts strict schema-versioned JSON data only, rejects unknown fields and invalid job/rule/scenario/action data, and converts valid documents into host-neutral profiles. See [profile format](XAIVER_PROFILE_FORMAT.md).
- `XaiverMachinistPlanner.EvaluateProjectedWithCooldownsAt` composes resource projection, confirmed Overheat cooldown events, charge readiness, and burst-window timing at one explicit horizon; it returns no plan if any input projection or action-family mapping is invalid.
- `XaiverMachinistPlanner.EvaluateWithCooldowns` derives the generic single-target/area charge-action readiness flags from a validated level-adjusted cooldown snapshot; ambiguous old/new action-family unlock states suppress evaluation. It does not invent charge recovery or read host state itself.
- `XaiverMachinistCooldownLedger` reduces only the level-adjusted Gauss Round/Ricochet or Double Check/Checkmate recast pair after a confirmed Heat Blast/Blazing Shot execution event; it consumes explicit cooldown observations and never infers casts or reads game memory. See [MCH charge-recast interaction contract](MCH_CHARGE_RECAST_INTERACTIONS.md).
- `XaiverActionDataCatalog` validates source-attributed action metadata (HTTPS URI, UTC retrieval time, patch, client distribution, terms, SHA-256, job/action uniqueness and source references). It does not invent IDs or assert source authority; human verification is still required.
- `ICombatSnapshotSource` is a read-only host-neutral boundary. `XaiverSnapshotSourceGuard` rejects unavailable, malformed, future-dated and stale snapshots before resolver evaluation; it does not retain host-owned objects or expose action/movement methods.
- Generic snapshots can carry player/target HP percentages, target distance, named resource values and named job-gauge values; rules can apply thresholds without assuming real game IDs or undocumented data.
- `XaiverSyntheticSnapshots` provides invented, deterministic test-only action/status IDs for repeatable scenarios.
- Resolution returns a structured result that distinguishes an implemented resolver with no decision from a job that has no implementation.
- The smoke suite validates catalog uniqueness, empty initial implementation state, synthetic resolver registration, resolution, duplicate rejection and unknown-job rejection.
- The Dalamud preview reports catalog size and actual registered resolver count; it does not claim any job rotation is complete.

## Machinist semantic planner

The independent MCH prototype in `XaiverMachinistPlanner` consumes normalized, caller-supplied combat state and returns semantic GCD/oGCD intents only. It does not contain live action IDs or submit actions. Overheat and charge actions use level-neutral single-target/area lanes so the approved data adapter can resolve current adjusted actions (for example, Heat Blast to Blazing Shot and Gauss Round/Ricochet to Double Check/Checkmate at their applicable traits). The planner supports explicit Heat/Battery ledger snapshots, caller-supplied resource events, bounded one/two-slot oGCD candidate ordering, and a time-aware Wildfire gate. `EvaluateProjectedAt` projects resource events through a specified instant and evaluates the burst window at that exact same instant; it fails closed when the resource projection is invalid. Wildfire additionally requires the supplied target-validity timestamp to cover the burst-window end. These are policy decisions over supplied inputs, not estimates of undocumented game timing.

The synthetic regression suite covers successful projected Heat planning, projected Battery/Queen threshold planning, Wildfire before/inside/outside a burst window, insufficient target lifetime, invalid resource projection, and one/two-slot weave budgets. These tests still require a successful CI run before the latest changes can be considered verified.

## Boundaries

The registry is not an ACR host entry point. It does not discover or call PromeRotation APIs, read game memory, intercept packets, inject code, submit actions, issue movement commands or automate gameplay. The current 21-job catalog is project metadata, not a claim of support or a statement about any third-party ACR's coverage.

## Implementation sequence

1. **Core contract** — job catalog, registration lifecycle, result states and deterministic tests. (In progress)
2. **Synthetic host fixtures** — the versioned JSON profile format and loader are implemented with synthetic regression cases; expand capability-specific fixtures without inventing live action data.
3. **Rotation primitives** — target selection policy, resource thresholds, cooldown planning, GCD/oGCD windows, combo and status predicates, all operating on immutable snapshots.
4. **Job profiles** — implement one job at a time from independently written specifications and synthetic scenarios; each profile remains unavailable until its tests pass.
5. **Adapter boundary** — the host-neutral read-only `ICombatSnapshotSource` contract is implemented. A host-specific adapter remains blocked until the public API15 contract, target client distribution and permission model are verified. See [API15 compatibility audit](PROMEROTATION_API15_COMPATIBILITY.md).
6. **ACR registration** — implement a real host entry point only when the supported public contract is known and compatible.
7. **Release qualification** — Windows build, deterministic regression suite, host compatibility tests in an approved environment, artifact and manifest verification.

## Definition of done for a job

A job is not marked available merely because a folder or profile class exists. It must have:
- an independently authored profile and documented assumptions;
- deterministic tests for opener/priority/resource/cooldown/target edge cases that the profile claims to handle;
- no fabricated action IDs or undocumented game data;
- repeatable smoke/regression results;
- explicit compatibility status for the intended game/client and host API.

## Default ACR status

**Built-in provider selected by default; job rotations and host integration are not yet available.** New configurations default to `XaiverBuiltIn`, and the Dalamud status/settings UI reports that selection. This is a provider choice in configuration only: it does not imply that any job rotation is implemented or that the provider is registered with PromeRotation. The current project has a loadable read-only Dalamud shell, a host-neutral resolver registry and a validated read-only snapshot-source boundary. Public PromeRotation API documentation currently describes the ACR section as a skeleton rather than a finalized contract. The reviewed API15 SDK README targets the China client, while the Taiwan/Traditional Chinese SDK listing reviewed is API13. See [API15 compatibility audit](PROMEROTATION_API15_COMPATIBILITY.md). The project does not yet register with PromeRotation. ACR registration and live game integration remain blocked until the host's public entry-point contract, SDK terms and permitted read surface are verified.
