# RotationSolverReborn architecture alignment — clean-room review

Reviewed: 2026-12-01
Reference: https://github.com/FFXIV-CombatReborn/RotationSolverReborn
Xaiver main baseline: `057a2129bcd2f24171bfe5f3e8bbcadd5ea50001` (PR #26 merged)

## Grounded upstream structure

The public upstream tree has `RotationSolver/Engine/Actions` (action metadata, readiness/cooldown, targeting and configuration), `RotationSolver/Engine/State` (job/GCD, combat, pets, territory), `RotationSolver/Rotations` grouped by Tank/Healer/Melee/Ranged/Magical, `RotationSolver/Integrations/IPC`, `RotationSolver/UI`, and a separate `RotationSolver.GameData` generator project. Its README describes guidance/training as well as full automatic execution. The license reported by GitHub is LGPL-3.0; upstream also includes COPYING and COPYING.LESSER.

**Boundary:** architectural concepts and public observable behavior may guide independently authored contracts, but no upstream source/assets/binaries are copied here. LGPL obligations must be reviewed before any actual upstream-derived integration. Xaiver does not implement upstream action execution, direct memory access, network interception, or bypasses. In particular, upstream's unsafe recast/ActionManager implementation is **not** a permitted Xaiver implementation template.

## Xaiver mapping and explicit gaps

| Upstream concern | Xaiver owned component | Current state / next gate |
|---|---|---|
| Action definitions and validity | `src/RotationEngine` immutable action snapshots, profile validation | Offline semantics exist. Real Global action/status identities **unapproved**; provenance and version review required |
| Combat state and job gauge | `src/DalamudPlugin` public Dalamud service read-only preview; snapshot-source guard | Basic MCH gauge observation exists. Job/target/condition freshness and completeness for recommendations **not established** |
| Per-job rotation providers | `src/RotationEngine` job catalog/resolver contracts | 21-job catalog is scaffolding, not 21 production rotations. MCH offline semantic prototype is first acceptance target |
| Cooldown, charges and adjustment | Host-neutral snapshot / independent resolver predicates | Require verified public API15 read-only source, charge/recast semantics, level sync and adjusted action mapping; **no fabricated defaults** |
| Targeting and AoE | `src/Spatial` offline analysis + independent validated target snapshots | AoE enemy-count/valid-target provenance must be explicit; no inferred live targeting from gauge alone |
| IPC / integrations | Future explicitly versioned, read-only optional adapter | No compatible Global API15 IPC contract verified; do not register a fake host adapter |
| UI and diagnostics | `src/DalamudPlugin` Xaiver status and offline preview | Must label synthetic preview distinct from confirmed live advice; absent observations fail closed |
| Test data and reproducibility | `src/Simulation`, smoke tests, `tools/global-mch-action-data` | Candidate importer remains review-only. No Action/Status IDs become approved by passing CI alone |

## MCH read-only recommendation acceptance sequence

1. **Data provenance gate:** manually dispatch Global MCH Data Intake on merged main. Require both Action and Status manifests, recorded schema/data release, source terms review, nonduplicated IDs, and explicit review of zero-level Action rows; no automatic promotion to runtime.
2. **Host observation gate:** document and verify permitted Global Dalamud API15 interfaces for action usability, adjusted IDs, cooldown group, charges, statuses, level sync, target count, GCD, movement and animation/weave constraints. Unsupported inputs must return `Unavailable`/diagnostic reason, never a guessed value.
3. **Snapshot contract gate:** immutable, fresh, internally consistent read-only observations with explicit provenance. Reject missing/expired/incoherent fields and ensure no stale recommendations leak across job/territory changes.
4. **Offline MCH gate:** replay deterministic single-target, multi-target, Overheat, Heat/Battery overflow, Wildfire/Queen, level-sync, charges and action-replacement fixtures. Assert both recommended action and explanation trace or a deliberate unavailable result.
5. **Runtime display gate:** UI **only** displays advice when all earlier gates pass and a live in-game observation is valid; no clicks, action queueing or unattended activation. The existing API15 plugin build alone does not satisfy this gate.
6. **In-game acceptance gate:** manual read-only verification with a Global client, no unsupported API calls, unloaded/disposed services cleanly, and a reproducible diagnostic report and test ZIP.

## Multi-job rollout (depends on MCH gates)

- First BRD/DNC through the same read-only contract and independently reviewed action/status catalog.
- Then melee (MNK/DRG/NIN/SAM/RPR/VPR), magical (BLM/SMN/RDM/PCT), tanks (PLD/WAR/DRK/GNB), healers (WHM/SCH/AST/SGE).
- Existing healer/melee/caster diagnostic PRs (#17/#18/#19) remain independent **offline diagnostics**, not complete rotations; resolve merge conflicts/tests separately and do not present them as runtime-ready.

## Workflow state and next action

- MCH intake run #46665193146 failed when XIVAPI returned `ClassJobLevel=0`; PR #26 adds review-only quarantine for these rows and was merged after CI success.
- A fresh manually dispatched data-intake run on main is required to establish that both manifests actually download. CI build success does **not** verify remote XIVAPI intake.
- Run a dedicated review of every candidate against the current Global patch and compatible license before placing any approved ID into a runtime fixture.
- This file is a review/acceptance specification, **not** a declaration that the upstream architecture was ported or that live recommendations work.
