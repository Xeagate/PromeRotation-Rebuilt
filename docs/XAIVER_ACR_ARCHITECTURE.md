# XaiverRotation development architecture

Xaiver uses the [PromeRotation v1.5.1.8 reference manual](reference/PROMEROTATION_1_5_1_8_ZH_TW.md) as an architectural reference: separate job rules, GCD and oGCD decisions, openers, encounter events, timeline nodes, configuration, and diagnostics. It does not use Prome's runtime, DLL loader, or SDK. The standalone Dalamud API 15 plugin has built-in PvE rotation logic for 21 standard combat jobs, and the Global client still needs in-game verification.

## Responsibility map

| Prome concept | Xaiver implementation and rules for future work |
| --- | --- |
| [Rotation entry and ordered resolvers](reference/PROMEROTATION_1_5_1_8_ZH_TW.md#pr-5-2), [decision resolver](reference/PROMEROTATION_1_5_1_8_ZH_TW.md#pr-5-3) | `CombatAutoRotation` owns the live session and dispatches to job-role executors. Keep reusable job policy and ordered candidate rules in `src/RotationEngine` where practical. The host-neutral profile/registry path is separate from live dispatch; do not infer that each live job is registered as a profile. |
| [GCD/oGCD scheduling](reference/PROMEROTATION_1_5_1_8_ZH_TW.md#pr-5-4) | Use observed GCD, recast, charges and animation lock, plus `XaiverWeaveBudget` where applicable. Retain job-specific short-cycle handling. The standalone plugin must still check the adjusted action, level, target, skill switches, and native readiness. Do not copy fixed timing thresholds from a different host. |
| [QT and hotkeys](reference/PROMEROTATION_1_5_1_8_ZH_TW.md#pr-5-5) | Use Xaiver's per-job preferences, action switches, and existing `/xaiver toggle`. Keep user configuration separate from decisions. Imported timeline plans cannot start a rotation or execute commands. |
| [Timeline node provider](reference/PROMEROTATION_1_5_1_8_ZH_TW.md#pr-5-7) | Register only typed, supported nodes in `XaiverTimelineJobNodes`. Separate parsing and validation (`XaiverPromeTimeline)), observation (`XaiverTimelineObservation`), and playback (`XaiverTimelinePlayback`). Imported skill nodes are cues only. The opt-in Bard song override is limited to one fight. |
| [Opener and encounter events](reference/PROMEROTATION_1_5_1_8_ZH_TW.md#pr-5-8), [event handling](reference/PROMEROTATION_1_5_1_8_ZH_TW.md#pr-5-9) | Put named opener sequences in `XaiverInCombatOpener` or a dedicated job policy. Claim once per observed fight and progress only after the relevant client action is accepted. Reset on new fights and cancel on invalid context. The current dedicated opener integration is Machinist's level-100 single-target tool sequence; it does not replace other jobs' existing opening logic. No pre-pull action queue. |
| [Diagnostics](reference/PROMEROTATION_1_5_1_8_ZH_TW.md#pr-5-10) | Surface the selected action, rejected candidates where available, and unmet requirements. Keep suggestions and client-accepted submissions distinct. Neither is proof of a server-side hit. |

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

See the [Prome integration guide (Traditional Chinese)](PROMEROTATION_INTEGRATION_ZH_TW.md) for supported imports. The [historical API 15 compatibility audit](PROMEROTATION_API15_COMPATIBILITY.md) concerns a third-party Prome ACR adapter, not the availability of Xaiver's own Dalamud plugin.
