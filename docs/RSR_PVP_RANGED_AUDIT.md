# PvP physical ranged source audit

Upstream: FFXIV-CombatReborn/RotationSolverReborn
Revision: ab85a41d0d1f9a009bbd45aacca3f55ab282eb90
Declared game version: 7.58

| Job | Source under RotationSolver/Rotations/Ranged | Dependencies to verify |
|---|---|---|
| MCH | Machinist/MCH_Default.PvP.cs | MachinistRotation, action availability, status predicates, next-GCD identity |
| BRD | Bard/BRD_Default.PVP.cs | BardRotation, action availability, status predicates, configuration, self-target semantics |
| DNC | Dancer/DNC_Default.PVP.cs | DancerRotation, channel state, action availability, range predicates, healing hooks |

All three inherit base fallback behavior. Reading these files alone does not establish complete behavior or compatible action IDs.

## Acceptance
- Verify upstream license and notices before copying code.
- Verify game-version-specific action and status mappings.
- Use isolated fictional snapshots and deterministic offline tests.
- Keep existing PvE state and execution unchanged.
- No live action submission or player targeting in this phase.
- Record actual build and test outcomes before marking any job complete.

Status: source inspected; implementation and validation pending.
