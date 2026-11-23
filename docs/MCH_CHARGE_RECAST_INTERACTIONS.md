# MCH Overheat Charge-Recast Interaction Contract

Status: **official Global action-guide mechanics reviewed; host-neutral cooldown event ledger and synthetic regression tests implemented; live event ingestion remains blocked on an approved read-only adapter**

Target client: **Global**
Target job: **Machinist**
Source: [Official FFXIV Machinist Job Guide](https://na.finalfantasyxiv.com/jobguide/machinist/)

## Verified action-guide facts

The current official Global job guide lists the following interactions and level-adjustment traits:

| Level band | Active single-target Overheat weaponskill | Active charge actions whose recast is reduced | Reduction |
|---|---|---|---:|
| Lv. 35–49 | Heat Blast | Gauss Round (Ricochet is not unlocked until Lv. 50) | 15 seconds to Gauss Round |
| Lv. 50–67 | Heat Blast | Gauss Round and Ricochet | 15 seconds each |
| Lv. 68–91 | Blazing Shot (Heat Blast upgraded at Lv. 68) | Double Check and Checkmate (not unlocked until Lv. 92) | No available recast to reduce |
| Lv. 92–100 | Blazing Shot | Double Check and Checkmate (Gauss Round and Ricochet upgraded at Lv. 92) | 15 seconds each |

The guide explicitly states that Heat Blast reduces the recast of Gauss Round and Ricochet by 15 seconds; Blazing Shot reduces Double Check and Checkmate by 15 seconds. It also states that Heat Blast is upgraded to Blazing Shot at level 68, while Gauss Round and Ricochet are not upgraded to Double Check and Checkmate until level 92. Therefore, at levels 68–91, Blazing Shot must not be treated as reducing Gauss Round/Ricochet: the new pair is not unlocked, and the guide does not say that Blazing Shot reduces the old pair. At level 92+, Blazing Shot reduces Double Check and Checkmate.

The guide lists Gauss Round at level 15 and Ricochet at level 50, so the ledger applies the Heat Blast reduction to Gauss Round alone at levels 35–49 and to both actions from level 50. The guide separately describes Auto Crossbow as an Overheat-only AoE weaponskill and does not list this charge-recast reduction on its action description. Xaiver must not apply the single-target reduction rule to Auto Crossbow.

## Required event contract

The planner must not simulate the reduction merely because an Overheat action is recommended or a GCD elapsed. A future adapter may submit a cooldown event only after it has independently confirmed the corresponding single-target Overheat weaponskill execution.

The event must include:

- A monotonic source sequence and authoritative event timestamp.
- The normalized executed action family: `HeatBlast` or `BlazingShot`.
- The active level-adjusted charge-action family resolved from reviewed Global data.
- Per-action current/max charge counts and the observed next-charge remaining-recast timer.
- A source/provenance identifier for the host observation.

The official guide grants a third Gauss Round/Ricochet charge at level 74; the ledger therefore accepts a host-reported maximum of up to three charges. It currently models one observed next-charge recast timer per action family and does not reconstruct multiple independent charge queues. A verified host adapter must provide the authoritative current/max charge counts and remaining recast values. The reducer must then:

1. Apply the 15-second reduction only to charge actions that are both in the level-adjusted effect pair and unlocked at the effective level.
2. Apply the reduction to each eligible recast instance according to the verified host cooldown model.
3. Clamp ready times at the event timestamp; never create negative remaining recast.
4. Reject stale, duplicate, out-of-order, malformed, or inconsistent events atomically.
5. Preserve an authoritative host observation as the source of truth when a later snapshot disagrees with projection; the ledger exposes a monotonic-sequence/timestamp reconciliation method.
6. Keep the action planner fail-closed when level-adjusted identity, charge count, or cooldown state is unknown.

## Regression matrix required before runtime use

- Levels 35–49: Heat Blast reduces Gauss Round; Ricochet remains locked.
- Levels 50–67: Heat Blast reduces both Gauss Round and Ricochet.
- Levels 68–91: Blazing Shot event does not reduce Gauss Round/Ricochet; Double Check/Checkmate are not yet unlocked.
- Level 92+: Blazing Shot event reduces Double Check and Checkmate recasts.
- Auto Crossbow does not trigger this single-target reduction.
- A merely proposed action does not trigger a reduction.
- One-, two-, and three-charge states are handled without inventing charges.
- Fully ready charges remain ready; partial recasts are reduced but never become negative.
- Duplicate, stale, out-of-order, and future-dated events fail closed.
- Authoritative snapshot reconciliation supersedes stale projections.
- Level-sync and patch-version fixtures cover every supported action-family transition.

## Current implementation boundary

The MCH planner now also exposes `EvaluateWithCooldowns`, which derives single-target/area charge readiness and charge-cap state from the cooldown ledger's level-adjusted observed charge counts. It still does not infer charge recovery when a timer reaches zero because the verified recharge interval and full multi-charge queue must come from the host. `XaiverMachinistCooldownLedger` now acceptss confirmed, sequenced Overheat execution events, applies the 15-second reduction to the level-appropriate pair, advances observed recast timers to an explicit horizon, and fails closed on unconfirmed casts, stale events, invalid level mappings, and atomic projection failures. Synthetic tests cover levels 35, 60, 68, 74, and 92, including the no-reduction gap at levels 68–91, pair isolation, natural cooldown passage, full charges, three-charge caps, Auto Crossbow rejection, authoritative reconciliation, duplicates, stale timestamps, and atomic rollback. It does not read live game state, infer casts, reconstruct multi-charge queues, or advance charge counts without authoritative host observations. `EvaluateProjectedWithCooldownsAt` composes the Heat/Battery projection, cooldown-event projection, ledger-derived charge readiness, and Wildfire burst-window evaluation at one shared timestamp; any invalid projection suppresses the plan.
