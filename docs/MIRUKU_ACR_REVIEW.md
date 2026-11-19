# MirukuACR research and Xaiver integration decision

Reviewed 2026-11-17. This is a technical provenance review, not legal advice.

## Repository facts

- Upstream: https://github.com/MilkVio/MirukuACR
- Default branch: `master`
- Reviewed tree commit: `6aa940d972eb16822c96cc637ee04c8558f03de7`
- Public repository, C# project; the inspected tree contains 612 file entries.
- GitHub repository metadata reports no declared license (`license: null`) and there is no root `LICENSE` file in the inspected tree.
- README describes a high-end ACR package for PromeRotation API 15 / China client.
- Project targets `.NET 10 / net10.0-windows`, allows unsafe blocks, and references `PromeRotation.SDK.API15 0.1.0-preview.7`.
- Upstream build configuration writes local output directly to the XIVLauncherCN PromeRotation ACR folder. Its release workflow produces `MilkVio.ACR.dll`, `latest.zip`, and a `repo.json` manifest.

## Scope visible from public metadata

The README names these 17 jobs: PLD, WAR, DRK, WHM, SCH, AST, SGE, MNK, DRG, NIN, SAM, VPR, MCH, DNC, SMN, RDM and PCT.

The release workflow's `supportedJobs` manifest names 18 jobs: PLD, WAR, DRK, WHM, SCH, AST, SGE, MNK, DRG, NIN, SAM, RPR, VPR, MCH, DNC, SMN, RDM and PCT.

The source tree contains additional job directories not present in those two public lists, including GNB and BLM, as well as RPR. Therefore README coverage, release-manifest coverage and source-tree presence are not equivalent. No job is marked implemented in Xaiver based solely on a folder name or manifest declaration.

README credits RyougiS for SCH, AST and SGE; it attributes the other listed rotations to MilkVio. Any future redistribution of those contributions requires clear permission and license terms from the relevant rights holders.

## MCH architecture research notes (structure-level only)

The public source tree was reviewed at the file-structure and responsibility level for the Machinist module. Relevant upstream file names include:

- `Planning/MachinistHeatPlanner.cs`, `MachinistBatteryPlanner.cs`, `MachinistWildfire.cs`, `MachinistQueen.cs`
- `Planning/MachinistModel.cs`, `MachinistState.cs`, `MachinistProjection.cs`, `MachinistRules.cs`
- `Planning/MachinistDispatch.cs`, `MachinistPartyClock.cs`, `MachinistWindowPlanner.cs`
- `MachinistWeaveLimiter.cs`
- `MachinistRotation.cs` and separate GCD/oGCD action resolver classes

This structure suggests useful *problem boundaries* for an independently designed MCH planner: resource forecasting, time projection, burst-window planning, Queen battery allocation, event reconciliation, and weave-slot budgeting. Xaiver's implementation must derive its own algorithms and tests; the names above are references for subsystem decomposition only, not permission to reproduce implementation details.

Xaiver work already completed in this direction:
- Host-neutral semantic MCH planner with GCD and oGCD intent lanes.
- An externally supplied 0–2 oGCD weave-slot budget; no oGCD intent is emitted when the host reports zero legal slots.
- Separate Global Action and Status candidate importers with explicit unreviewed status and provenance metadata.
- CI syntax/help checks for both importers.

Still not implemented:
- Verified live job-gauge and status snapshot adapter.
- Time-based heat/battery projection and simulation using verified patch data.
- Wildfire hit/event reconciliation and Queen deployment timeline.
- Verified action replacement/adjusted-ID resolution and in-game regression testing.

## Decision

No upstream source, comments, assets, test fixtures, binaries or implementation details have been copied into Xaiver. The absence of a license means the repository's public visibility is not a grant to modify or redistribute its source.

The current Xaiver work is limited to:
- Rename the existing read-only API 15 preview identity to Xaiver.
- Keep the independently written host-neutral resolver and deterministic simulator.
- Record public job-coverage metadata and integration blockers.
- Do not compile or load MirukuACR assemblies, and do not decompile the proprietary PromeRotation SDK.

## What is still required for a real default-ACR integration

1. Written license/redistribution permission covering the relevant MirukuACR code and each contributor's work, or an independently specified feature list suitable for a genuinely clean-room implementation.
2. A verified PromeRotation API15 ACR entry-point/registration contract and its applicable SDK terms. A normal Dalamud `IDalamudPlugin` shell is not an ACR.
3. A job-by-job feature specification, test fixtures and supported game-version policy.
4. Windows/API15 build and host compatibility tests in an approved environment.
5. A separate decision on any live game-control behavior. Xaiver currently remains read-only and does not submit actions or automate combat.

Until these conditions are met, the Xaiver plugin shell must continue to display that ACR registration and live host state are not connected.

## Sources

- https://github.com/MilkVio/MirukuACR
- https://github.com/MilkVio/MirukuACR/blob/master/README.md
- https://github.com/MilkVio/MirukuACR/blob/master/MilkVio/MilkVio.csproj
- https://github.com/MilkVio/MirukuACR/blob/master/.github/workflows/release.yml
