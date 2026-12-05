# Xaiver Machinist Default Preset — Independent Specification

Status: **semantic intent planner implemented; game-action mapping and host integration remain blocked on verified patch-specific data**  
Job: Machinist (MCH)  
Preset key: `mch.default`  
Preset version: `0.1.0-design`

## Scope and provenance

This is an independently authored behavior specification for Xaiver's first default job preset. It uses the broad feature categories visible in the public 外部職業參考 Machinist implementation as a requirements reference: separate GCD/oGCD decision lanes, opener selection, heat/battery planning, Overheat and Wildfire windows, tool cooldowns, Queen deployment, AoE mode and user toggles.

No upstream source code, binaries, action tables, comments, or opener scripts are copied. The upstream repository currently has no declared license, so this document does not grant permission to reuse its implementation.

This preset intentionally contains **no real action IDs, status IDs, or invented timings**. It cannot yet be registered as an executable profile. Those values must be filled from independently verified, patch-specific public game data for the intended client distribution.

## Default behavior

### 1. Decision lanes

1. Validate the combat snapshot and reject stale, malformed, or contradictory data.
2. Evaluate emergency/mandatory state transitions.
3. Evaluate burst-window oGCD candidates subject to animation-lock/weave budget supplied by an approved host adapter.
4. Evaluate the highest-priority eligible GCD.
5. Evaluate ordinary oGCD maintenance only when it does not clip the next GCD.
6. Fall back to the basic combo or a safe no-action result.

The current Xaiver semantic snapshot accepts an externally computed available oGCD weave-slot count (0–2) and refuses to select an oGCD when the count is zero. The live host adapter still does not provide a verified timing snapshot, so this guard is only as accurate as its caller and does not yet prove real-time weave safety.

### 2. GCD priority model

The following are semantic priorities, not action IDs or a rigid universal opener:

| Priority | Intent | Eligibility concept |
|---|---|---|
| Critical | Continue an active Overheat sequence | Overheat state active; use the appropriate heat spender while the window remains |
| High | Spend a ready high-potency tool | Tool available, unlocked, and appropriate for the target mode |
| High | Use a prepared/empowered tool | Reassemble or equivalent empowerment is active and the selected tool is valid |
| High | Spend a prepared follow-up tool | Follow-up state is active and the follow-up action is available |
| Burst | Align major GCD damage with Wildfire/burst window | Burst toggle enabled and the action can land within the intended window |
| Normal | Maintain the single-target combo | Valid target and combo state |
| Normal | Use the AoE combo/area tool set | AoE toggle enabled and target-count policy is met |
| Fallback | Return no action | No verified action is ready |

The exact ordering among Drill, Air Anchor, Chainsaw, Excavator, Full Metal Field and their current-patch successors must be validated against the chosen patch and level-sync rules before implementation.

### 3. oGCD priority model

- Wildfire: align with the configured burst policy and a valid target; do not start a window when required follow-up capacity is unavailable.
- Barrel Stabilizer / heat generation: avoid overcapping heat and coordinate with the configured Overheat plan.
- Reassemble: reserve for the configured high-value tool unless the user enables free-spend behavior.
- Rook/Automaton Queen: deploy according to battery threshold and burst-alignment policy; prevent battery overcap.
- single-target / area charge actions and charge-based attacks: avoid charge overcap while preserving weave capacity for higher-priority burst actions.
- Role actions and defensive utility: separate opt-in policy; never silently consume offensive weave budget.

### 4. Resource policy

- Heat: maintain a configurable target band; avoid overcap and avoid entering Overheat when the remaining window cannot be used effectively.
- Battery: deploy the Queen at a configurable threshold or during the selected burst alignment window; avoid overcap.
- Charges: prefer charge-overcap prevention, but allow configurable reserve thresholds for burst.
- Wildfire: track the window as a distinct planning state; do not assume hit count or timing without verified event/snapshot data.

### 5. Default toggles

| Toggle | Default | Meaning |
|---|---:|---|
| Auto single-target/AoE | On | Select target mode using a configurable target-count threshold |
| Burst alignment | On | Align major cooldowns and resource spend |
| Wildfire | On | Permit Wildfire under the burst policy |
| Overheat | On | Permit Overheat when the resource/window checks pass |
| Automaton Queen | On | Permit Queen deployment under battery policy |
| Reassemble | On | Reserve empowerment for configured high-value tools |
| Spend charges freely | Off | Keep charge reserve for planned burst |
| Fast burst | Off | Allow a less conservative burst schedule |
| Auto opener | Off | Do not run a scripted opener until a patch/client-specific opener is verified |
| Potion | Off | Never use consumables automatically by default |

### 6. Opener policy

The default preset does not ship a fixed scripted opener yet. An opener is patch-, level-, encounter-, latency- and party-buff-sensitive. The initial default is a conservative priority-based ramp-up. Scripted openers can be added as separately versioned presets after their action sequence and regression scenarios are independently validated.

## Current Xaiver implementation

`src/RotationEngine/Jobs/PhysicalRanged/MCH/XaiverMachinistPlanner.cs` implements a host-neutral semantic planner. Its input includes `AvailableOgcdSlots` (0–2); when no legal slot is reported, the planner suppresses all oGCD intents, and when two slots are reported it returns no more than the two highest-priority candidates. `EvaluateProjected` combines explicit Heat/Battery event projection with resource-threshold planning; `EvaluateProjectedAt` additionally evaluates the caller-supplied Wildfire window at the same timestamp as the resource horizon and fails closed on invalid projection or insufficient target lifetime. The deterministic synthetic tests cover single-target/AoE selection, Overheat continuation, Reassemble intent, Wildfire time gates, target expiry, Heat/Battery projections, Queen/Hypercharge thresholds, charge reserve policy, oGCD priority fallback, one/two-slot caps, no-target safety, GCD readiness and invalid inputs. These tests use semantic flags and synthetic resource events only; they do not validate real game action IDs, potency, cooldowns, unlock levels, live animation locks or client behavior. The planner is not registered as a live MCH rotation and cannot submit actions.

## Required runtime data before activation

- Verified action IDs, unlock levels, GCD classification, charges and cooldown semantics.
- Verified MCH job gauge mapping for Heat and Battery.
- Verified player status mapping for Overheat, Wildfire, Reassemble and tool follow-ups.
- Target count / AoE selection contract.
- GCD remaining time, animation lock and weave budget from an approved read-only snapshot adapter.
- Client distribution and game patch explicitly pinned in the action-data provenance catalog.
- Level-sync and action replacement/adjusted-ID regression fixtures.
- Named scenarios for single-target, AoE, low level, level sync, burst, resource overcap, cooldown drift, missing target, death/revive and delayed/missing events.

## Activation gate

This document is a design preset only. It must not be shown as a working rotation or registered as `Prototype` until the real action data is verified and executable profile scenarios pass. It must not be marked `Available` until the intended client host integration and compatibility checks are complete.

## Clean-room implementation checklist

- [x] Independent MCH behavior specification authored.
- [x] Default user-facing toggle policy defined.
- [ ] Verify patch-specific public MCH action and status data with terms/provenance.
- [x] Add a host-neutral available-oGCD-slot input and suppress oGCD intents when no slot is available.
- [ ] Add verified MCH gauge, GCD timing, animation-lock and status-duration fields to the live snapshot adapter.
- [ ] Implement the MCH semantic rule set using Xaiver's evaluator.
- [ ] Add synthetic regression scenarios for every priority branch.
- [ ] Add real-data regression fixtures for supported patch/client combinations.
- [ ] Integrate the preset selector into the Xaiver settings UI.
- [ ] Verify approved host lifecycle and compatibility before any live integration.


### Level-adjusted action lanes

The planner uses normalized semantic lanes rather than assuming a single hotbar action name remains valid at every level:

| Semantic lane | Official Global action progression | Adapter requirement |
|---|---|---|
| Single-target Overheat | Heat Blast, upgraded to Blazing Shot by the level 68 trait | Supply readiness for the currently adjusted action |
| Area Overheat | Auto Crossbow | Supply readiness only while Overheated and the adjusted action is available |
| Single-target charge action | Gauss Round, upgraded to Double Check by the level 92 trait | Resolve current adjusted action and remaining charges |
| Area charge action | Ricochet, upgraded to Checkmate by the level 92 trait | Resolve current adjusted action and remaining charges |

The planner's `ContinueOverheatSingleTarget`, `ContinueOverheatArea`, `UseSingleTargetChargeAction`, and `UseAreaChargeAction` intents are semantic lanes, not action IDs or display names. The read-only adapter must resolve the correct current action from verified level, trait, unlock, replacement, cooldown and charge data. It must not submit an unadjusted base action merely because the base action's name appears in a profile.

### Semantic planner policy refinements

- Wildfire respects the default burst-alignment gate and waits unless the normalized snapshot reports an active burst window.
- The planner returns the semantic tool intent selected for Reassemble, rather than an ambiguous prepared-tool marker alone.
- Hypercharge and Queen deployment remain eligible at high gauge values so the overcap guard does not accidentally block spending the resource.


## Verified official action semantics (Global job guide, Patch 7.5)

The official North American FFXIV job guide is used here only to verify action names, unlock levels and stated mechanics; it does not expose the game Action IDs needed by Xaiver's runtime catalog. It confirms Hypercharge costs 50 Heat, Overheat grants five stacks, Heat Blast is the single-target Overheat weaponskill, Auto Crossbow is the AoE Overheat weaponskill, and Automaton Queen costs 50 Battery. It also states that Full Metal Field is not affected by Reassemble, and that Chain Saw grants Excavator Ready with Chain Saw changing to Excavator while that status is active.

Source: https://na.finalfantasyxiv.com/jobguide/machinist/ (official job guide; page directs readers to Patch 7.5 notes). This source is Global/NA distribution documentation and is not proof of Taiwan-client data parity. No action IDs have been inferred from it.


### Additional semantic rules

- During Overheat, select the single-target Heat Blast/Blazing Shot lane or the AoE Auto Crossbow lane according to target mode; do not try to activate Hypercharge again while already overheated.
- Prefer the Excavator follow-up when its ready state is present because the official guide describes Chain Saw changing into Excavator during that proc.
- Reassemble selection excludes Full Metal Field because the official guide explicitly says that action is not affected by Reassemble.
- Single-target and area charge actions are held by default unless the normalized state reports their charge cap is reached; the optional free-spend setting disables that reserve policy.

- Barrel Stabilizer is modeled as granting the official `Hypercharged` status (and its Full Metal Machinist follow-up), not as directly generating Heat. The planner only requests it when the normalized snapshot says the status is absent.


### Resource projection and reconciliation

`XaiverMachinistResourceLedger` is a deterministic, host-neutral reducer for Heat and Battery. It accepts only explicit resource deltas with caller-supplied monotonic sequence numbers and timestamps, rejects duplicate/stale/out-of-order events, rejects non-finite or out-of-range values atomically, and replaces the projection only with a newer authoritative observation.

The ledger intentionally does not infer resource costs from action names, passive regeneration, or patch-specific action behavior. A future adapter must supply verified events and authoritative snapshots from an approved read-only source. Until then, these tests are synthetic and do not represent live game telemetry.


The ledger also exposes an atomic horizon projection over an ordered list of explicit scheduled events. It applies only events at or before the requested horizon, ignores later events, and rolls back the entire projection if an included event is invalid, stale, out of order, or would overcap a gauge. It does not advance Heat or Battery merely because time passes.


### Resource projection implementation checklist

- [x] Add a host-neutral resource ledger for explicit Heat/Battery deltas.
- [x] Reject duplicate, stale, out-of-order, non-finite and out-of-range resource updates.
- [x] Reconcile against a newer authoritative snapshot.
- [x] Add atomic horizon projection over explicitly scheduled resource events.
- [x] Add deterministic synthetic tests for projection success, rollback and horizon boundaries.
- [ ] Connect verified live resource observations after an approved read-only adapter is available.


### Planner integration

The semantic planner now has an overload that consumes a `XaiverMachinistResourceState` and uses its Heat/Battery values for resource-threshold decisions. Combat state, action readiness, target information and timing remain separate caller-supplied inputs. This avoids silently mixing two independent gauge values while preserving the requirement that live observations must come from a verified read-only adapter.


### Projected decision evaluation

`XaiverMachinistPlanner.EvaluateProjected` now composes the resource ledger and semantic planner. It projects only caller-supplied, ordered resource events to a requested horizon, then evaluates the planner using the resulting Heat/Battery snapshot. If projection validation fails, it returns no plan (fail-closed). This is deterministic forecast plumbing, not a live clock or a source of guessed action effects. Callers must provide verified event deltas and an authoritative starting snapshot.


### Time-aware burst alignment

`XaiverMachinistPlanner.EvaluateAt` accepts an explicit burst window (`StartsAt`, `EndsAt`) and optional target-valid-until timestamp. Wildfire alignment is considered active only when the evaluation time is inside the window and the supplied target validity reaches the window end. Missing target-validity information fails closed for the alignment gate. No burst duration, target lifetime, GCD cadence or Wildfire hit count is inferred by Xaiver; the adapter or encounter planner must supply these values from a verified source.



### Combined resource and burst-window projection

`EvaluateProjectedAt` uses the requested resource horizon as the exact evaluation instant for the supplied Wildfire burst window. The target-validity timestamp must cover the entire supplied burst window; absent or short target lifetime suppresses Wildfire. Invalid Heat/Battery event projection returns no plan. This keeps projected gauges and time-aware burst gating in one deterministic decision and deliberately does not estimate missing events or timing.

### One- and two-slot oGCD planning

The semantic plan now exposes a primary and optional secondary oGCD intent. It returns at most the number of intents allowed by the caller-supplied legal weave-slot count (0–2), preserving the authored priority order: Wildfire, Barrel Stabilizer, Hypercharge, Queen, Gauss Round, Ricochet. This is a candidate ordering only; actual action lock durations, queue timing, cooldown conflicts and legal execution must be validated by an approved host timing adapter before runtime use.
