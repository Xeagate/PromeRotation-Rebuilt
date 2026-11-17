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
- Local editor supports event editing, history, keyboard adjustments and validated import/export. Its Node.js server binds only to 127.0.0.1, restricts methods to GET/HEAD, enforces path containment and emits browser security headers.
- Timeline JSON is validated independently of the browser editor and expanded into deterministic start/end occurrences.
- Equal-time starts are ordered before ends; events with the same boundary type retain source order.
- Occurrences are descriptive by default. Explicit event-id bindings may apply synthetic action use, status application or GCD windows; event categories never imply behavior.
- Each boundary captures before/after action-charge, status-stack and GCD state, and records applied/rejected outcomes.
- Deterministic scenario summaries export JSON or RFC 4180-style CSV; full simulation traces also export per-boundary before/after state in JSON/CSV.

## Spatial
- Independent 2D primitives: circle, axis-aligned rectangle, donut, cone and simple polygon.
- Signed clearance convention: positive inside, zero on boundary, negative outside.
- Synthetic arena safe-zone scoring, constant-velocity and piecewise-linear moving-circle prediction, future safe-zone preview, static A* and time-expanded A* with wait steps and continuous relative-motion collision checks. The time-expanded planner rejects starts already inside a predicted hazard.
- Spatial output is informational only; it never controls a live character.

## Extensions
- Strict manifest metadata validation: semantic version, relative assembly path, SHA-256, HTTPS source and a minimal permission allow-list.
- Local artifact verification checks the declared SHA-256, caller-supplied license compatibility and path containment/reparse points. It never loads or executes assemblies.
- A plugin loader and cryptographic publisher-signature trust model are not implemented.

## Host Adapter
- Not implemented.
- Any future adapter must use permitted public APIs, respect SDK/license and host terms, own subscription/unload lifecycle and remain behind a feature boundary.
- No memory scanning, injection, raw packet capture, anti-cheat workarounds or live movement/action submission.
