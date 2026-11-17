# PromeRotation API15 compatibility audit

Audit date: 2026-11-17

## Decision

**ACR host integration remains blocked.** The independent Xaiver engine can consume validated, immutable snapshots, but this repository does not yet have a verified PromeRotation ACR entry point, lifecycle, registration contract, or permission model that can be implemented without guessing.

This is an evidence record, not an implementation copied from another ACR.

## Public evidence reviewed

1. [PromeRotation official documentation repository](https://github.com/PromeRotation/PromeRotation-Docs)
   - The public API index describes the ACR domain as rotation metadata, lifecycle, resolvers, opener, QT, context and registration.
   - The ACR category is currently a documentation skeleton; the index explicitly says the categories are being established and stable contracts, type indexes and examples are future work.
   - The public API context document says naming, signatures and compatibility commitments are not finalized.
   - It identifies mixed query/mutation APIs and unclear ownership as issues that still need to be resolved.
2. [PromeRotation API15 SDK repository](https://github.com/PromeRotation/PromeRotation-SDK/tree/api15)
   - Its README targets .NET 10 / `net10.0-windows`, Dalamud API 15 and the China client (XIVLauncherCN).
   - The package contains compile-time reference assemblies only; it does not provide runtime assemblies. A running host installation is still required.
   - The repository's API15 project file currently declares package version `0.1.0-preview.6`.
3. [PromeRotation.SDK.API15 on NuGet](https://www.nuget.org/packages/PromeRotation.SDK.API15)
   - The public package listing reports `0.1.0-preview.8` as the latest API15 package at the time of this audit.
   - The NuGet package version and the SDK repository project's declared version are not identical. Xaiver must pin and verify a deliberate package version rather than silently infer that the repository branch and feed are synchronized.
4. [PromeRotation RotationTemplate](https://github.com/PromeRotation/RotationTemplate)
   - The public README says the template was extracted from LccMch and retains a Chinese API wrapper while clearing job logic into TODOs.
   - Its tutorial describes `IRotation`, `RotationMetadata`, resolver lists and an author-named output directory, but it is a tutorial for that template revision, not a versioned stable API contract.
   - The template includes active game-control concepts. Xaiver does not copy its implementation or adopt its action-submission behavior.
5. [Dalamud v15 release notes](https://dalamud.dev/versions/v15/)
   - API15 is associated with .NET 10 and the Dalamud v15 branch.

## Compatibility risks

| Area | Evidence | Xaiver decision |
|---|---|---|
| API15 runtime | Dalamud API15 / .NET 10 | Keep the existing read-only API15 shell build separate from ACR registration |
| Client distribution | SDK repository README targets XIVLauncherCN | Do not assume the current shell build proves compatibility with the Traditional Chinese client |
| SDK package | Repository project says preview.6; NuGet listing says preview.8 | Pin only after checking package contents, license and target client |
| ACR lifecycle | Public ACR category has no finalized contract | Do not invent interface names, attributes, callbacks or loader behavior |
| Read surface | Public API context identifies query/mutation boundaries as unresolved | Keep Xaiver's adapter contract read-only and host-neutral |
| Game control | Template tutorial demonstrates action requests, queueing and target operations | Out of scope for the current Xaiver rebuild |

## Client target is a release blocker

API15 package availability is not enough to establish support for every regional client. The public SDK README reviewed here explicitly names the China client. The public NuGet listing for `PromeRotation.SDK.TC` describes API13, not API15.

Until the intended client distribution is verified against the actual host release and a supported SDK package, Xaiver must not advertise regional compatibility. The current CI job proves that the read-only Dalamud shell compiles against the provisioned development files; it does not prove PromeRotation ACR compatibility or Taiwan-client compatibility.

## Independent implementation boundary

Xaiver's host-neutral engine accepts only its own immutable `CombatSnapshot` DTOs. The new `ICombatSnapshotSource` boundary is read-only by contract and its guard rejects unavailable, malformed, future-dated and stale snapshots before resolution.

No host-specific adapter is included. In particular, no code is added for:
- live action submission or action queueing;
- movement, facing or target switching;
- memory reads, packet interception, hooks or injection;
- anti-cheat bypass or unattended gameplay.

## Requirements to unblock ACR integration

1. A versioned, public ACR contract that explicitly covers metadata, construction, lifecycle, resolver invocation, registration and unload.
2. A confirmed client distribution and matching PromeRotation/Dalamud API level.
3. SDK package terms and redistribution/runtime-loading constraints reviewed for that target.
4. A documented, permitted read-only combat-state surface with ownership, thread and freshness guarantees.
5. A host compatibility test in the intended client environment.

Until all five are met, the ACR status remains **not integrated**. A successful compile of the Dalamud shell must never be presented as successful ACR registration.
