# Upstream license and provenance review

Reviewed 2026-11-17. This is an engineering review, not legal advice.

| Upstream repository | Observed role | License status | Decision |
|---|---|---|---|
| PromeRotation/MasterPlayer | PromeRadar satellite plugin: radar, AOE/world drawing, mechanic scripts, movement planning, replay and skill sequences | No overall license declared; Spatial subtree documents AGPL-3.0 provenance | Do not copy source or assets; independently implement general concepts |
| PromeRotation/PromeRotation-Docs | External plugin/ACR API reference and tutorials | No license declared | Treat as factual public documentation only; author new docs/code |
| PromeRotation/WebTimeline | Timeline editor, timeline flattening, ACR simulation, FFLogs comparison and skill database | No license declared | Independently rebuild; do not copy implementation, fixtures, skill data or UI assets |
| PromeRotation/RotationTemplate | C# ACR starter template; README attributes extraction to LccMch | No license declared | Do not copy template source |
| PromeRotation/PromeRotation-SDK | API15 compile-time reference package and NuGet packaging | Special restrictions; not a source license | Evaluate only within its stated compile-time ACR/extension purpose and dependency terms |
| PromeRotation/PromeRotation-CommunityRegistry | Community ACR/plugin registry | No license declared | Create an independent registry format |
| MilkVio/MirukuACR | API15 high-end ACR bundle, including tank, healer and DPS job folders | No GitHub license metadata or root LICENSE found in reviewed tree | Do not copy or redistribute source/binaries; see [MirukuACR review](MIRUKU_ACR_REVIEW.md) |

## Key findings

- The SDK LICENSE says reference assemblies are for compiling PromeRotation ACRs/extensions; it does not grant a PromeRotation source-code license. PromeRotation assemblies remain proprietary unless separately licensed.
- `MasterPlayer/src/Spatial/README.md` says the Spatial/SafeZoneReborn code and related data/helpers were migrated from `PromeRotation/PromeRotation-1.0` and retain GNU AGPL v3. A BSD 3-Clause notice also applies to BossModReborn material.
- Missing GitHub license metadata is not permission to copy, modify, or redistribute.
- SDK third-party notices identify separately licensed dependencies. Recheck each notice before distributing any dependency or binary.

## Clean-room rules

1. Do not copy/paste upstream source, comments, test fixtures, icons, screenshots, documentation prose, or bundled game data.
2. Do not decompile proprietary binaries or reconstruct private implementation details.
3. Publicly documented API signatures may inform a future adapter only within applicable SDK/API license and host terms.
4. Record source, version, license and redistribution obligations for every dependency.
5. If future work requires AGPL-covered code, obtain legal review and make an explicit licensing decision first.
6. No game-memory access, packet interception, anti-cheat evasion, or unattended gameplay automation.

## Sources

- https://github.com/PromeRotation/MasterPlayer
- https://github.com/PromeRotation/PromeRotation-Docs
- https://github.com/PromeRotation/WebTimeline
- https://github.com/PromeRotation/RotationTemplate
- https://github.com/PromeRotation/PromeRotation-SDK
- https://github.com/PromeRotation/PromeRotation-CommunityRegistry
