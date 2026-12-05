# RSR PvP rotation integration — architecture and acceptance plan

Status: **design only / no live PvP executor connected**.

## Sources inspected
- `FFXIV-CombatReborn/RotationSolverReborn` main, `RotationSolver/Rotations/**/**_Default.PVP.cs` and `MCH_Default.PvP.cs`; there are 21 job-specific PvP files.
- `Xeagate/XaiverRotation` main, `src/RotationEngine/PvP/XaiverPvpCatalog.cs`, `XaiverPvpPractice.cs`, `src/DalamudPlugin/PvP/XaiverPvpPanel.cs`, `CombatAutoRotation.cs`.
- RSR reports LGPL-3.0 in GitHub repository metadata; check license obligations and preserve provenance before copying/adapting code. Xaiver uses MIT.

## Current contract
- PvP catalog is reference-only: `XaiverPvpReadiness.ReferenceOnly`; does not authorize action execution.
- PvP practice is synthetic and must remain disconnected from client data and action sending.
- PvE `CombatAutoRotation.ReadArmContext` refuses `ClientState.IsPvP`; preserve the guard and all existing PvE tests.

## Recommended separate components
1. **PvP action metadata/version manifest:** pin RSR commit and supported game patch, map PvP action/status IDs from verified client data; fail closed for unknown or changed IDs.
2. **Pure PvP snapshot:** job, GCD/cooldown, available PvP action rows, status and guarded-state evidence, HP, target state, line-of-sight/range evidence. Never infer missing information.
3. **Per-job PvP decision policies:** traceable ordered candidate suggestions, one source file per job; do not paste RSR inheritance and `CanUse` calls directly since Xaiver has no matching RSR engine.
4. **Read-only preview and trace:** source/version, candidate, why, missing preconditions; no target selection or action submission as part of initial integration.
5. **Independent tests:** deterministic snapshots for all 21 jobs, cooldown/status changes, missing metadata, defensive pressure, opponent guard and job switch; verify PvE remains unchanged.

## Representative RSR logic mapping (MCH)
| RSR behavior | Xaiver implementation target |
| --- | --- |
| Check `BraveryPvP` and `DervishPvP` in emergency ability | separately modeled support candidates with verified availability |
| Prefer `AnalysisPvP` when next GCD is Drill/Bioblaster/Air Anchor/Chain Saw | pure combo precondition/candidate; no direct RSR `IAction` dependency |
| `WildfirePvP` depends on Overheated status | explicit status evidence check |
| `BlazingShotPvP` requires Overheated and excludes Analysis status | priority evaluation and regression tests |
| Drill, Bioblaster, Air Anchor, Chain Saw, Scattergun, Blast Charge | version-pinned ordered GCD candidates, guarded by cooldown/replacement metadata |

## Acceptance gates
- [ ] Record exact RSR revision and license notices
- [ ] Verify official patch and 21 job-specific PvP action/status IDs
- [ ] Implement separate typed PvP snapshot and decision API
- [ ] Add first MCH decision profile and repeatable snapshot tests
- [ ] Expand to all remaining 20 job files
- [ ] Build `src/RotationEngine` and `src/DalamudPlugin` in supported environment
- [ ] Run existing and newly added regression suites
- [ ] Validate against actual game PvP client data, carefully and without claiming unperformed checks

This design document **does not claim** a functioning PvP rotation or live execution support. Game service terms prohibit unauthorized tools/automation; users must account for that risk.
