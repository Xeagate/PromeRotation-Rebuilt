# Architecture

```text
Host Adapter (future; optional and separately reviewed)
       | immutable snapshots
       v
Rotation Engine -----> explainable decisions
       |
       v
Offline Simulation

Timeline Editor <----> Versioned Timeline JSON
Spatial Geometry ----> Offline mechanic preview
Registry ------------> Extension manifest validation
```

## Rotation Engine
- Immutable snapshot input.
- Ordered resolvers with explicit priority.
- Decision result includes resolver and human-readable reason.
- Validate action unlock/usability before returning a decision.
- Job logic belongs in separately authored resolver packages.

## Host Adapter
- Converts supported host API observations into immutable snapshots.
- Owns subscriptions and unload/disposal lifecycle.
- No memory scanning, injection, raw packet capture or anti-cheat workarounds.
- Live action submission is out of scope until permissions and terms are reviewed.

## Timeline and Simulation
- Versioned JSON contract for boss/player/mitigation/manual events.
- Virtual monotonic clock and deterministic event ordering.
- Fixtures must be independently authored and anonymized.
- Report expected/actual decisions, reasons and timestamps.

## Spatial and Registry
- Future geometry primitives: circle, rectangle, cone, donut and polygon.
- Safe-zone preview tested with synthetic fixtures; no live movement submission.
- Extension manifests record version, source, license and supported host API.
