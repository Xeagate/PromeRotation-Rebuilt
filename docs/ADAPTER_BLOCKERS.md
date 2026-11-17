# Host adapter feasibility and blockers

Reviewed 2026-11-17 against the public API15 SDK branch and public documentation tree.

## Confirmed SDK facts

- The SDK repository default branch is `api15`.
- Its README targets `.NET 10 / net10.0-windows`, Dalamud API 15 and the XIVLauncherCN environment.
- The published NuGet package is `PromeRotation.SDK.API15` version `0.1.0-preview.6`.
- The package contains compile-time reference assemblies only; it has no runtime `lib` assets.
- The SDK license says its PromeRotation binary references are for compiling PromeRotation ACRs/extensions. It does not license PromeRotation source code; PromeRotation assemblies remain proprietary.
- Third-party reference assemblies carry their own terms, including AGPL-3.0 for Dalamud-derived references. Do not redistribute these binaries as part of this project.

## MirukuACR default ACR integration

The public `MilkVio/MirukuACR` repository was reviewed separately. GitHub reports no license and the inspected default-branch tree contains no root `LICENSE`. Its README, release manifest and source-tree job folders disagree on job coverage. The README credits RyougiS for SCH/AST/SGE and MilkVio for the other listed jobs. No source, binary, assets or implementation has been copied. A real port requires written rights-holder permission or an independent feature specification, plus a verified PromeRotation ACR entry-point contract. Details: [MIRUKU_ACR_REVIEW.md](MIRUKU_ACR_REVIEW.md).

## Public documentation coverage

The public documentation tree contains some usable references for game state, party/target helpers, drawing, and event subscriptions. However, the following relevant sections are placeholders or do not currently expose a complete, verifiable contract in the reviewed tree:

- PromeRotation-specific ACR lifecycle and registration. The public Dalamud `IDalamudPlugin` lifecycle is now implemented by the API 15 shell, but that does not define the proprietary ACR registration contract.
- ACR/resolver entry-point contract and required attributes.
- Action availability/queueing semantics and combat-control permissions.
- Spatial/movement adapter contracts.
- Host-side unload, subscription disposal and compatibility guarantees.

The repository intentionally does not infer proprietary API signatures from binary metadata or decompile SDK assemblies.

## Decision

Do not add a live host adapter yet. The current implementation remains host-neutral and consumes immutable snapshots supplied by a future adapter.

A future adapter requires:
1. Maintainer-approved or otherwise clearly documented public API contracts for plugin lifecycle and ACR entry points.
2. A reviewed permission and safety model for reading combat state.
3. An isolated Windows/API15 build environment with the SDK package restored from its official source.
4. A host test harness or maintainer-approved test environment for lifecycle and compatibility checks.
5. A separate legal review of SDK and all transitive dependency obligations before distributing any binary.

## Scope that is safe to complete now

- Offline resolver and simulation engine.
- Timeline authoring and validation.
- Synthetic geometry, safe-zone analysis and offline route preview.
- Extension manifest validation without loading or executing extension assemblies.

No game-memory access, packet interception, injection, anti-cheat bypass, live movement, or unattended action submission is introduced.
