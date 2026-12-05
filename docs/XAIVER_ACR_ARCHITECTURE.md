# XaiverRotation development architecture

The [XaiverRotation developer manual](reference/XAIVER_DEVELOPER_MANUAL_ZH_TW.md) defines this project’s implementation boundaries: separate job rules, GCD and oGCD decisions, openers, encounter events, timeline nodes, configuration, and diagnostics. The standalone Dalamud API 15 plugin has built-in PvE rotation logic for 21 standard combat jobs; Global in-game verification remains pending.

## Responsibility map

| Xaiver development area | Implementation and rules for future work |
| --- | --- |
| [Rotation entry and ordered job rules](reference/XAIVER_DEVELOPER_MANUAL_ZH_TW.md#xaiver-rotation) | `CombatAutoRotation` owns the live session and dispatches to job-role executors. Keep reusable job policy and ordered candidate rules in `src/RotationEngine` where practical. The host-neutral profile/registry path is separate from live dispatch; do not infer that each live job is registered as a profile. |
| [GCD/oGCD scheduling](reference/XAIVER_DEVELOPER_MANUAL_ZH_TW.md#xaiver-rotation) | Use observed GCD, recast, charges and animation lock, plus `XaiverWeaveBudget` where applicable. Retain job-specific short-cycle handling. The standalone plugin must still check the adjusted action, level, target, skill switches, and native readiness. Do not copy fixed timing thresholds from a different host. |
| [Settings and hotbar commands](reference/XAIVER_DEVELOPER_MANUAL_ZH_TW.md#xaiver-controls) | Use Xaiver's per-job preferences, action switches, and existing `/xaiver toggle`. Keep user configuration separate from decisions. Imported timeline plans cannot start a rotation or execute commands. |
| [Timeline nodes](reference/XAIVER_DEVELOPER_MANUAL_ZH_TW.md#xaiver-timeline) | Register only typed, supported nodes in `XaiverTimelineJobNodes`. Separate parsing and validation (`XaiverTimelinePlan`), observation (`XaiverTimelineObservation`), and playback (`XaiverTimelinePlayback`). Imported skill nodes are cues only. The opt-in Bard song override is limited to one fight. |
| [Opener and encounter events](reference/XAIVER_DEVELOPER_MANUAL_ZH_TW.md#xaiver-opener) | Put named opener sequences in `XaiverInCombatOpener` or a dedicated job policy. Claim once per observed fight and progress only after the relevant client action is accepted. Reset on new fights and cancel on invalid context. The current dedicated opener integration is Machinist's level-100 single-target tool sequence; it does not replace other jobs' existing opening logic. No pre-pull action queue. |
| [Diagnostics and verification](reference/XAIVER_DEVELOPER_MANUAL_ZH_TW.md#xaiver-verification) | Surface the selected action, rejected candidates where available, and unmet requirements. Keep suggestions and client-accepted submissions distinct. Neither is proof of a server-side hit. |

For a runnable example of the decision adapter and opener lifecycle, see the [IRotation and opener chapter](reference/XAIVER_DEVELOPER_MANUAL_ZH_TW.md#xaiver-irotation). The plugin uses its internal `IRotation` to dispatch the live lifecycle; the offline example does not register external DLLs. The controller owns wipe/reset, same-encounter resurrection and targeting.

## Live and offline paths

- **Live**: Dalamud game state → PvE context and target checks → job candidate rules → native readiness and user gates → action submission (or a suggestion in practice mode). Do not submit from UI drawing or from timeline imports.
- **PvP reference**: The [independent job catalog and display filter](PVP_ARCHITECTURE.md) read only the client action sheet; they do not enter the PvE resolver, practice mode, or the submission path.
- **Offline**: `ICombatSnapshotSource` and `XaiverSnapshotSourceGuard` → validated immutable snapshot → `ResolverPipeline` / `XaiverPriorityRotation` → semantic decision and diagnostic trace. Use [versioned JSON profiles](XAIVER_PROFILE_FORMAT.md) or deterministic synthetic fixtures. This path has no game-action API.
- **Job-specific policies**: Some jobs need independent charge, resource or short-cycle rules. The [Machinist charge-recast contract](MCH_CHARGE_RECAST_INTERACTIONS.md) is one example, not a model that every job needs.

## Checklist for changing a job

1. Identify the job, sync levels and game data being targeted. Verify native action and status IDs rather than deriving them from translated names. Record references and assumptions.
2. Separate single-target and AoE priorities, GCDs and weaves, and preserve confirmed combo, charge and proc state. Handle missing targets, downtime, disabled skills and unexpected native responses without waiting indefinitely.
3. For an opener, test accepted actions, unavailable actions, late entry, same-fight restart, target changes and the next fight. For a timeline change, test timestamp boundaries, unsupported nodes, and whether fight-local state resets.
4. Add deterministic regression coverage, build the API 15 plugin, and verify the packaged manifest and update feed before publishing a new build. Record Global in-game results separately; a successful build does not establish gameplay correctness.

See [Xaiver timeline compatibility](XAIVER_TIMELINE_RUNTIME.md) for supported imports and [the developer manual](reference/XAIVER_DEVELOPER_MANUAL_ZH_TW.md) for build and release verification.
