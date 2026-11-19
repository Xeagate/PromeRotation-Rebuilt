# Global MCH Action and Status Data Intake Gate

Status: **candidate importers and CI checks implemented; live candidate manifests still require an explicit intake run and manual review**
Target client: **Global (EN/JA/DE/FR distribution)**
Target job: Machinist (MCH)
Target baseline: **the exact Global game patch reported by the data source at import time**

## Why this gate exists

The official Global job guide confirms current MCH action names, unlock levels, GCD/oGCD classification, gauge costs, and action-replacement behavior. It does not publish numeric Action IDs or Status IDs. Xaiver must not derive IDs from action names, third-party examples, or memory.

XIVAPI v2 search returns each matching sheet row's `row_id`, selected fields, data release version, and schema identifier. Current search/sheet endpoints use the latest enabled game-data release; a `version` parameter does not select historical sheet data. A schema can be pinned, but that does not freeze the game data. See the official [search guide](https://v2.xivapi.com/docs/guides/search/) and [version/schema guide](https://v2.xivapi.com/docs/guides/pinning/).

## Importers

- Action candidates: `tools/global-mch-action-data/import-xivapi-mch-actions.mjs`
  - Searches `Action` rows with `+ClassJobCategory.MCH=true`.
  - Validates row ID, English name, unlock level, MCH category, duplicate IDs, pagination consistency, schema, and data release version.
- Status candidates: `tools/global-mch-action-data/import-xivapi-mch-statuses.mjs`
  - Searches the `Status` sheet separately by a small exact-name allowlist.
  - Records unmatched names rather than inventing IDs.
  - Does not infer Action-to-Status links, duration, stack, or refresh semantics.

Both require Node.js 20+, use built-in APIs only, and write local review-only JSON manifests. Neither writes to the production catalog. Both mark output `UNREVIEWED_CANDIDATES` and record retrieval time, client distribution, language, schema, data release, API version snapshot, and SHA-256 of raw search responses. The hash is an integrity fingerprint of the fetched response text, not proof of upstream authenticity.

## Manual intake workflow

Run GitHub Actions workflow **Global MCH Data Intake** using `workflow_dispatch`. It generates both Action and Status candidate manifests and uploads them together as the `global-mch-action-status-candidates` artifact for seven days. This workflow is intentionally manual: unreviewed upstream data must not be pulled into every build or silently committed.

## Review process

1. Confirm the recorded game-data release and schema; do not infer patch from the date alone.
2. Review every Action candidate against the official Global job guide: name, unlock level, GCD/oGCD classification, charge/recast semantics, and replacement/proc behavior.
3. Review every Status candidate against its actual effect semantics, source action, duration, stack/refresh behavior, and level availability. A name match alone is not sufficient.
4. Verify that each Status row is the correct player-applied status, not an enemy debuff or similarly named unrelated status.
5. Review applicable source terms before redistributing data.
6. Create a reviewed, immutable fixture with provenance. CI must validate uniqueness, source references, job/category ownership, levels, and expected action/status names.
7. Re-run and diff after each game patch. Never silently overwrite a reviewed fixture.

## Initial MCH coverage checklist

Action coverage includes core combo/AoE, Hypercharge and Overheat actions, Drill/Bioblaster/Air Anchor/Chain Saw/Excavator/Full Metal Field, Wildfire/Detonator, Barrel Stabilizer, Automaton Queen actions, Reassemble, and Gauss Round/Ricochet charge actions.

Status discovery allowlist currently includes Overheated, Wildfire, Reassembled, Hypercharged, Full Metal Machinist, Excavator Ready, Chain Saw Ready, Drill Ready, and Air Anchor Ready. This is a discovery list only. XIVAPI may use different names, some entries may not exist as Status rows, and some proc behavior may be represented by action replacement rather than a status row.

## Runtime safety requirements

- Keep the semantic planner independent of raw IDs.
- Resolve replacement actions using an approved live host snapshot/action-adjustment contract; do not assume a base Action ID remains executable during a proc.
- Include level-sync fixtures (at least levels 30, 35, 52, 58, 66, 80, 90, 92, 94, 96, and 100).
- Include charge count, cooldown, status duration, target count, GCD remaining, animation lock, and weave budget before enabling live decisions.
- No profile may be registered as executable until reviewed real-data fixtures and adapter tests pass.
- Do not inspect process memory, intercept packets, inject code, or bypass anti-cheat. Use documented game-data sources and approved host APIs.

## Explicit non-claims

- No Action ID or Status ID is approved for runtime use yet.
- The live intake workflow has not been run as part of this commit; no candidate manifest is being claimed as collected.
- No redistribution license is assumed.
- No live MCH runtime adapter or in-game action submission is implemented by this data gate.
- The current MCH planner remains a host-neutral semantic prototype.
