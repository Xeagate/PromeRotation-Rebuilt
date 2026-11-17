# Architecture

```text
Optional Host Adapter (not implemented; separately reviewed)
       | immutable snapshots
       v
Rotation Engine -----> decision + resolver trace
       |                         ^
       v                         |
Offline Simulation --------------+
       ^
       |
Timeline JSON -> validated scenario -> deterministic occurrence stream

Spatial Geometry -> safe-zone scoring -> offline A* path preview
```

## Rotation Engine
- Immutable snapshot input.
- Ordered resolvers with explicit priority.
- Evaluation returns a decision and ordered trace entries for match/reject reasons.
- Validate action unlock/usability/cooldown before returning a decision.
- Job logic belongs in separately authored resolver packages.

## Simulation
- Monotonic virtual clock and stable event ordering.
- Sequential action-charge consumption/recovery.
- GCD readiness and generation-safe status expiry.
- No game-client, process-memory or network integration.

## Timeline
- Versioned JSON contract for boss/player/mitigation/manual/simulated events.
- Local editor supports event editing, history, keyboard adjustments and validated import/export.
- Timeline JSON is validated independently of the browser editor and expanded into deterministic start/end occurrences.
- Equal-time starts are ordered before ends; events with the same boundary type retain source order.
- Occurrences are descriptive by default. Explicit event-id bindings may apply synthetic action use, status application or GCD windows; event categories never imply behavior.
- Each boundary captures before/after action-charge, status-stack and GCD state, and records applied/rejected outcomes.
- Deterministic scenario summaries export JSON or RFC 4180-style CSV; full simulation traces also export per-boundary before/after state in JSON/CSV.

## Spatial
- Independent 2D primitives: circle, axis-aligned rectangle, donut, cone and simple polygon.
- Signed clearance convention: positive inside, zero on boundary, negative outside.
- Synthetic arena safe-zone scoring, constant-velocity moving-circle prediction at a requested time, and bounded-grid A* path preview.
- Spatial output is informational only; it never controls a live character.

## Extensions
- Strict manifest metadata validation: semantic version, relative assembly path, SHA-256, HTTPS source and a minimal permission allow-list.
- Manifest validation does not load or execute assemblies. A plugin loader and signing/trust model are not implemented.

## Host Adapter
- Not implemented.
- Any future adapter must use permitted public APIs, respect SDK/license and host terms, own subscription/unload lifecycle and remain behind a feature boundary.
- No memory scanning, injection, raw packet capture, anti-cheat workarounds or live movement/action submission.
