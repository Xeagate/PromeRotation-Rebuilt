# PromeRotation ACR workflow alignment

Audit date: 2026-11-30

## Purpose

This document records how Xaiver will align its independently implemented architecture with the public PromeRotation ACR development workflow. It is an implementation map, not a claim that Xaiver is already a registered ACR.

## Official workflow observed

The official ACR tutorial and RotationTemplate describe a PromeRotation ACR as a C# class library loaded by the PromeRotation host. The documented contract includes:

- A public, concrete class with a public parameterless constructor implementing `IRotation`.
- `RotationMetadata(jobId, displayName, author, version)`.
- An output directory whose final folder name matches the metadata author.
- Host callbacks `NextAlways()`, `NextGcd()`, `NextOffGcd()`, `GetOpener()`, `GetEventHandler()`, `DrawSettings()`, `DrawQTs()` and `UpdateDebugStatus()`.
- Ordered GCD and oGCD resolver lists. The first resolver whose `Check()` succeeds supplies the next candidate.
- Separate opener, event-handler, job-helper, skill/buff data, QT/settings and UI responsibilities.
- Build milestones followed by actual in-host validation.

The official tutorial and template are documented around XIVLauncherCN paths and host dependencies. Their structure is useful; their source, wrapper implementation, sample IDs, and client-specific build paths are not copied into Xaiver.

## Xaiver's matching architecture

| Official responsibility | Xaiver implementation / next task |
|---|---|
| ACR class-library entry | Separate adapter project, only after Global host compatibility is established. |
| Rotation metadata | Xaiver identity and MCH job metadata will be emitted by the adapter, not the current Dalamud shell. |
| GCD resolver chain | Existing semantic planner plus readiness gate; map intents to host actions only from verified action data. |
| oGCD resolver chain | Existing ordered candidates and 0–2 weave-slot budget; host adapter must independently validate animation lock and timing. |
| Always resolver | No behavior until a concrete, permitted use case is defined. |
| Opener | Convert independently authored opener data into host opener objects after the contract is verified. |
| Event handler | Scoped event bridge with explicit ownership and disposal; no guessed callbacks. |
| QT/settings | Persisted Xaiver options mapped to host QT/UI when the Global contract is available. |
| Debug status | Show every resolver's pass/fail reason and the selected candidate. |
| Job helper/data | Keep semantic MCH policy separate from source-attributed game data; do not invent IDs or copy third-party tables. |

## Current Global-client gate

The reviewed official API15 SDK README explicitly targets XIVLauncherCN. The current public documentation does not establish a Global-client API15 ACR contract or supported SDK package. Xaiver therefore keeps the engine host-neutral and the Dalamud shell read-only. It will not substitute a China-client SDK or an API13 package to produce a misleading Global build.

A PromeRotation adapter may be added only after:
1. A supported Global-client host/API target is identified or confirmed in writing by maintainers.
2. The exact SDK and ACR interface version is pinned.
3. Package licensing and third-party notices are reviewed for build and distribution.
4. A permitted read-only combat snapshot source and its thread/freshness guarantees are documented.
5. A real Global-client host test can validate loading, callback lifecycle, GCD/oGCD candidate delivery, QT, opener and unload.

## Validation milestones

- [x] Host-neutral MCH planner with explicit GCD/oGCD intents and decision reasons.
- [x] Offline test bench exercising single-target, AoE, Overheat and custom state.
- [x] Read-only Dalamud shell with load/dispose lifecycle and status/settings UI.
- [ ] Build and load the shell in the user's Global Dalamud environment.
- [ ] Implement a Global-compatible PromeRotation ACR adapter.
- [ ] Verify MCH action catalog, cooldown/charge data and status data against a supported source.
- [ ] Validate ACR callback behavior and full MCH rotation in a permitted Global host test environment.

## References

- https://github.com/PromeRotation/PromeRotation-Docs
- https://github.com/PromeRotation/PromeRotation-Docs/blob/main/ACR%20%E6%96%B0%E6%89%8B%E6%95%99%E7%A8%8B%EF%BC%9A%E4%BB%8E%20Rider%20%E5%88%B0%20%E8%AF%97%E4%BA%BA%E5%AE%9E%E6%88%98.md
- https://github.com/PromeRotation/RotationTemplate
- https://github.com/PromeRotation/PromeRotation-SDK
- https://github.com/PromeRotation/PromeRotation-CommunityRegistry
