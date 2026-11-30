# PromeRotation official-project alignment

Audit date: 2026-11-30

## Scope and decision

Xaiver will use the public PromeRotation organization as its primary host-compatibility reference. This audit does not authorize copying source code from the official template, third-party ACRs, SDK binaries, or undocumented interfaces.

The target remains **Global / international client**. No reviewed official SDK package currently establishes a Global-client API15 target. Therefore the project must not switch its build to a China-client SDK merely to obtain a successful compile.

## Official repositories reviewed

| Repository | Public purpose / evidence | Xaiver use |
|---|---|---|
| [PromeRotation-Docs](https://github.com/PromeRotation/PromeRotation-Docs) | Official API reference, ACR tutorials and developer knowledge base. The ACR API area has previously been identified as a skeleton without finalized signatures/lifecycle guarantees. | Source of truth when stable, versioned contracts are published. |
| [PromeRotation-SDK](https://github.com/PromeRotation/PromeRotation-SDK) | Compile-time SDK reference packages. API15 branch README targets .NET 10, Dalamud API15 and XIVLauncherCN. | Track package/terms/version; not proof of Global compatibility. |
| [RotationTemplate](https://github.com/PromeRotation/RotationTemplate) | ACR project template showing coordinator, GCD/oGCD resolvers, opener, event handler, job helpers, QT/settings and UI separation. Its README says it was extracted from LccMch and retains a Chinese API wrapper. | Architectural vocabulary and separation-of-concerns reference only. Do not copy its wrapper or inherited implementation. |
| [PromeRotation-CommunityRegistry](https://github.com/PromeRotation/PromeRotation-CommunityRegistry) | Curated community ACR/plugin registry. | Future packaging/discovery reference only; not a runtime API contract. |
| [WebTimeline](https://github.com/PromeRotation/WebTimeline) | Timeline editor project in the official organization. | Compare editor interoperability only; Xaiver already has an independent timeline lab. |

## SDK/client compatibility findings

Public NuGet listings reviewed on 2026-11-30:

- `PromeRotation.SDK.API15` latest listed version: `0.1.0-preview.8`, targeting `net10.0-windows7.0`. The SDK repository README identifies the API15 package line with the China client (XIVLauncherCN).
- `PromeRotation.SDK.CNGL` latest listed version: `0.1.0-preview.3`, targeting .NET 10 / API15 and explicitly identified as China (CNGL).
- `PromeRotation.SDK.TC` latest listed version: `0.1.0-preview.2`, targeting .NET 9 / API13 and explicitly identified as Traditional Chinese client (繁中服).
- No Global/international-client SDK package or matching public compatibility statement was found in the reviewed official organization/package listings.

These package names and target frameworks are evidence of published package targets, not proof that a package is compatible with another client distribution. Do not substitute API15 CN/CNGL for Global, or API13 TC for API15 Global.

## Official ACR loading workflow

The official ACR tutorial documents a PromeRotation ACR as a C# class library loaded by the host, not as an ordinary `IDalamudPlugin`. It specifies a public concrete `IRotation` implementation with a public parameterless constructor, `RotationMetadata(jobId, displayName, author, version)`, and an output directory whose final folder matches the metadata author. The documented callback surface includes `NextAlways`, `NextGcd`, `NextOffGcd`, opener selection, event handler, QT/settings drawing and debug-status reporting.

The official template organizes GCD and oGCD decisions as ordered `IDecisionResolver` lists, with the first successful `Check()` selected. It also separates opener, event handler, job helper, skill/buff data, QT/settings and UI. The public API documentation category for ACR remains a documentation skeleton, so tutorial examples are useful evidence of the current workflow but are not a substitute for a versioned, Global-compatible SDK contract.

These examples are tied to XIVLauncherCN paths and dependencies. Xaiver adopts the architecture and lifecycle concepts only; it does not copy the template source, `ApiHelper` wrapper, sample action IDs or host-specific install paths.

See [the detailed Xaiver workflow map](PROMEROTATION_ACR_WORKFLOW.md) for the implementation mapping and validation gates.

## Map RotationTemplate concepts to Xaiver

| Template concept | Xaiver counterpart / next boundary |
|---|---|
| Rotation coordinator | Existing job catalog, resolver registry and `ResolverPipeline`; future host adapter may compose these after a stable contract exists. |
| GCD resolver | Existing semantic planner and final action-readiness gate. Preserve ordered candidate evaluation and GCD gating. |
| oGCD resolver | Existing primary/secondary oGCD candidate ordering with explicit weave-slot budget. Host timing/animation-lock checks remain adapter responsibilities. |
| Opener manager/checker | Existing timeline authoring/simulation can represent scripted sequences; a job opener profile must be independently specified and regression-tested. |
| QT/settings | Existing persisted `XaiverBuiltIn` provider choice and host-neutral planner options. A real host QT binding is deferred until the public API is stable. |
| Event handler/lifecycle | Keep host lifecycle isolated from the engine. A future bridge must subscribe/unsubscribe deterministically and dispose all event handlers; do not guess event names or callbacks. |
| Job helper and data files | Keep job policy semantic and data source-attributed. No fabricated Action/Status IDs; no copying template data tables. |
| ApiHelper wrapper | Do not import or reproduce it. It is a large host-specific wrapper, and the template README says it is retained from an upstream ACR-derived project. |

## Integration gates

The following must all be satisfied before adding a PromeRotation-specific adapter:

1. A versioned public ACR contract covering metadata, construction, lifecycle, GCD/oGCD resolver registration, opener/QT integration, callback threading and unload.
2. A public SDK package explicitly targeting the Global client distribution and matching Dalamud/API level, or written maintainer confirmation of compatibility.
3. Package license and third-party notices reviewed for the intended build and distribution.
4. A documented, permitted read-only combat-state surface with ownership, thread and freshness guarantees.
5. An approved Global-client host test environment and repeatable compatibility tests.

## Current implementation status

- Xaiver's engine and MCH planner remain host-neutral and semantic.
- The Dalamud shell remains read-only.
- No PromeRotation ACR registration, live action submission, movement, memory access, packet interception, injection or anti-cheat bypass is implemented.
- The MCH offline test bench remains usable as a semantic decision test, not an in-game rotation.
- Do not mark Global support or a job rotation as production-ready until the gates above are met.

## Sources

- https://github.com/PromeRotation
- https://github.com/PromeRotation/PromeRotation-Docs
- https://github.com/PromeRotation/PromeRotation-SDK/tree/api15
- https://github.com/PromeRotation/RotationTemplate
- https://github.com/PromeRotation/PromeRotation-CommunityRegistry
- https://www.nuget.org/packages/PromeRotation.SDK.API15
- https://www.nuget.org/packages/PromeRotation.SDK.CNGL
- https://www.nuget.org/packages/PromeRotation.SDK.TC