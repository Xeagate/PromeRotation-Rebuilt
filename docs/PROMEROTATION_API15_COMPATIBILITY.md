# PromeRotation API15 and client compatibility audit

Audit date: 2026-11-30

## Decision

**Global-client ACR host integration remains blocked.** Xaiver's independent engine can consume validated immutable snapshots, but no reviewed official PromeRotation source establishes a Global-client API15 SDK target or a finalized ACR registration/lifecycle contract.

This is an evidence record, not an implementation copied from another ACR.

## Official organization review

See [official-project alignment](PROMEROTATION_OFFICIAL_ALIGNMENT.md) for the repository-by-repository mapping and integration gates.

1. [PromeRotation official documentation](https://github.com/PromeRotation/PromeRotation-Docs): the ACR API material previously reviewed is a documentation skeleton; stable signatures, lifecycle, registration and compatibility guarantees are not finalized.
2. [PromeRotation SDK repository](https://github.com/PromeRotation/PromeRotation-SDK/tree/api15): the API15 README targets .NET 10 / `net10.0-windows`, Dalamud API15 and XIVLauncherCN. It describes compile-time references, not runtime host binaries.
3. [PromeRotation.SDK.API15 on NuGet](https://www.nuget.org/packages/PromeRotation.SDK.API15): latest listed version reviewed 2026-11-30 is `0.1.0-preview.8`, targeting `net10.0-windows7.0`.
4. [PromeRotation.SDK.CNGL on NuGet](https://www.nuget.org/packages/PromeRotation.SDK.CNGL): latest listed version reviewed is `0.1.0-preview.3`, targeting .NET 10 / API15 and identified as China (CNGL).
5. [PromeRotation.SDK.TC on NuGet](https://www.nuget.org/packages/PromeRotation.SDK.TC): latest listed version reviewed is `0.1.0-preview.2`, targeting .NET 9 / API13 and identified as Traditional Chinese client.
6. [PromeRotation RotationTemplate](https://github.com/PromeRotation/RotationTemplate): its README documents coordinator, resolver, opener, event-handler, QT/settings and UI separation. It also says the template was extracted from LccMch and retains a Chinese API wrapper. Xaiver uses only the architectural concepts; it does not copy the wrapper or inherited implementation.

## Compatibility risks

| Area | Evidence | Xaiver decision |
|---|---|---|
| Global client | No Global/international-client SDK package or matching public compatibility statement found in the reviewed official organization/package listings | Do not claim Global compatibility; do not substitute CN/CNGL or TC SDKs |
| API15 runtime | SDK API15 package targets .NET 10 / Windows and is a compile-time reference package | Keep SDK compilation separate from host runtime/registration proof |
| Traditional Chinese client | TC package listing identifies API13 / .NET 9 | Do not assume TC API13 is compatible with Global API15 |
| ACR lifecycle | Public ACR documentation has not established a finalized versioned contract | Do not invent interfaces, attributes, callbacks or loader behavior |
| Read surface | Query/mutation ownership and allowed read-only host contracts remain insufficiently established | Keep Xaiver's adapter contract host-neutral and read-only |
| Template provenance | RotationTemplate README says it was extracted from LccMch and retains a Chinese API wrapper | Do not copy its implementation or wrapper |

## Global client is a release blocker

API15 package availability is not enough to establish support for every regional client. The reviewed API15 SDK README explicitly names XIVLauncherCN. The reviewed TC package is API13, and CNGL is explicitly a China API15 package. No reviewed package establishes a Global/international-client API15 target.

Until the intended Global client distribution is verified against the actual host release and a supported SDK package, Xaiver must not advertise Global compatibility. The current read-only Dalamud shell build does not prove PromeRotation ACR compatibility or Global-client compatibility.

## Independent implementation boundary

Xaiver's host-neutral engine accepts only its own immutable `CombatSnapshot` DTOs. The `ICombatSnapshotSource` boundary is read-only by contract and its guard rejects unavailable, malformed, future-dated and stale snapshots before resolution.

No host-specific PromeRotation adapter is included. In particular, no code is added for:
- live action submission or action queueing;
- movement, facing or target switching;
- memory reads, packet interception, hooks or injection;
- anti-cheat bypass or unattended gameplay.

## Requirements to unblock ACR integration

1. A versioned, public ACR contract that explicitly covers metadata, construction, lifecycle, resolver invocation, registration and unload.
2. A public SDK package explicitly targeting the Global client distribution and matching Dalamud/API level, or written maintainer confirmation of compatibility.
3. SDK package terms and third-party notices reviewed for the intended build and distribution.
4. A documented, permitted read-only combat-state surface with ownership, thread and freshness guarantees.
5. A host compatibility test in the intended Global client environment.

Until all five are met, the ACR status remains **not integrated**. A successful compile of the read-only shell must never be presented as successful ACR registration.