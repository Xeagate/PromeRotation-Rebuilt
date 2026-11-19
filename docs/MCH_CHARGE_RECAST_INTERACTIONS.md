# MCH Overheat Charge-Recast Interaction Contract

Status: **official Global action-guide mechanics reviewed; runtime event ingestion and cooldown projection are not implemented**

Target client: **Global**
Target job: **Machinist**
Source: [Official FFXIV Machinist Job Guide](https://na.finalfantasyxiv.com/jobguide/machinist/)

## Verified action-guide facts

The current official Global job guide describes the following charge-recast interactions:

| Overheat weaponskill | Acquired | Charge actions whose recast is reduced | Reduction |
|---|---:|---|---:|
| Heat Blast | Lv. 35 | Gauss Round and Ricochet | 15 seconds each |
| Blazing Shot | Lv. 68 | Double Check and Checkmate | 15 seconds each |

The guide separately describes Auto Crossbow as an Overheat-only AoE weaponskill and does not list this charge-recast reduction on its action description. Xaiver must not apply the single-target reduction rule to Auto Crossbow.

The guide lists Gauss Round and Ricochet at earlier levels and Double Check and Checkmate from level 92. The exact level-adjusted action identity must come from reviewed Global action data and the approved host action-adjustment contract; this document does not assign Action IDs or infer an ID replacement chain.

## Required event contract

The planner must not simulate the reduction merely because an Overheat action is recommended or a GCD elapsed. A future adapter may submit a cooldown event only after it has independently confirmed the corresponding single-target Overheat weaponskill execution.

The event must include:

- A monotonic source sequence and authoritative event timestamp.
- The normalized executed action family: `HeatBlast` or `BlazingShot`.
- The active level-adjusted charge-action family resolved from reviewed Global data.
- Per-action charge count and each charge's observed ready-at / remaining-recast state.
- A source/provenance identifier for the host observation.

The reducer must then:

1. Apply the 15-second reduction to the two corresponding charge actions only.
2. Apply the reduction to each eligible recast instance according to the verified host cooldown model.
3. Clamp ready times at the event timestamp; never create negative remaining recast.
4. Reject stale, duplicate, out-of-order, malformed, or inconsistent events atomically.
5. Preserve an authoritative host observation as the source of truth when a later snapshot disagrees with projection.
6. Keep the action planner fail-closed when level-adjusted identity, charge count, or cooldown state is unknown.

## Regression matrix required before runtime use

- Levels 35–67: Heat Blast event reduces the Gauss Round and Ricochet recasts.
- Levels 68–91: Blazing Shot event reduces the level-appropriate pair after action identity is confirmed by the catalog.
- Level 92+: Blazing Shot event reduces Double Check and Checkmate recasts.
- Auto Crossbow does not trigger this single-target reduction.
- A merely proposed action does not trigger a reduction.
- One-, two-, and three-charge states are handled without inventing charges.
- Fully ready charges remain ready; partial recasts are reduced but never become negative.
- Duplicate, stale, out-of-order, and future-dated events fail closed.
- Authoritative snapshot reconciliation supersedes stale projections.
- Level-sync and patch-version fixtures cover every supported action-family transition.

## Current implementation boundary

The current MCH planner consumes caller-supplied readiness booleans for its single-target and area charge actions. The Heat/Battery ledger does not model cooldowns. This document records the verified game mechanic and the required adapter contract only; it does not claim that charge recast projection or live cooldown observation is implemented.
