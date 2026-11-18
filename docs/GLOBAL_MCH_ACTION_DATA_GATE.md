# Global MCH Action Data Intake Gate

Status: **source discovery complete; numeric action/status mapping not yet imported**
Target client: **Global (EN/JA/DE/FR distribution)**
Target job: Machinist (MCH)
Target baseline: **the exact Global game patch reported by the data source at import time** (do not infer a patch from a guide crawl date)

## Why this gate exists

The official Global job guide confirms current MCH action names, unlock levels, GCD/oGCD classification, gauge costs, and action-replacement behavior. It does not publish numeric Action IDs or Status IDs. Xaiver must not derive IDs from action names, third-party examples, or memory.

The XIVAPI v2 documentation describes a sheet search endpoint that returns each matching row's `row_id` and selected fields. It returns the data release version and schema identifier used for the response. Important limitation: the current search/sheet endpoints use the latest enabled game-data release; the `version` parameter does not select historical sheet data. The schema can be pinned, but this does not freeze the game data. A row ID may be recorded as an Action ID only after the returned row is confirmed to be from the Action sheet and the MCH class/job category and localized name fields match the intended action.

## Approved discovery path

1. Run `node tools/global-mch-action-data/import-xivapi-mch-actions.mjs` (Node.js 20+) to retrieve all current Global Action rows matching `+ClassJobCategory.MCH=true`. The importer paginates results, validates the MCH category and level fields, and writes a review-only candidate manifest under `artifacts/`.
2. Record the response's game-data release version, schema identifier, retrieval time, endpoint, and SHA-256. Pin the schema for reproducible field mapping. Since search uses the latest enabled game-data release, rerun after every patch and diff against the previously reviewed fixture; do not claim historical patch pinning.
3. Query the `Status` sheet separately for the MCH statuses needed by the adapter. Do not infer Status IDs from Action rows. The current importer intentionally does not import statuses.
4. Verify every imported action against the official Global job guide: name, unlock level, GCD/oGCD type, charge/recast semantics, and any replacement/proc behavior.
5. Store the original source URI, retrieval timestamp (UTC), exact patch, client distribution, terms/licensing note, and SHA-256 of the exact downloaded source payload in the provenance manifest.
6. Generate a reviewed, immutable fixture from that manifest. CI must validate unique IDs, source references, job/category ownership, levels, and expected action/status names.
7. Re-run the extraction and diff the fixture after every game patch. Never silently overwrite a pinned dataset.

## Importer and review boundary\n\nThe importer is at `tools/global-mch-action-data/import-xivapi-mch-actions.mjs`. It is intentionally read-only with respect to production catalogs: it downloads the latest Global Action sheet candidates and writes a local JSON artifact, not a committed game-data file. The artifact is marked `UNREVIEWED_CANDIDATES`. Review the terms, row names, job category, levels, and patch delta before creating a checked-in fixture.\n\nXIVAPI search documentation: https://v2.xivapi.com/docs/guides/search/\nXIVAPI stability documentation: https://v2.xivapi.com/docs/guides/pinning/\n\n## Initial MCH action coverage

The first mapping batch must cover, where present in the pinned Global Action sheet:

- Core combo and AoE: Split Shot, Slug Shot, Clean Shot, Heated Split Shot, Heated Slug Shot, Heated Clean Shot, Spread Shot, Scattergun.
- Heat / Overheat: Hypercharge, Heat Blast, Blazing Shot, Auto Crossbow.
- Tools and follow-ups: Drill, Bioblaster, Air Anchor, Chain Saw, Excavator, Full Metal Field.
- Burst / resources: Wildfire, Detonator, Barrel Stabilizer, Automaton Queen, Queen Overdrive, Pile Bunker, Crowned Collider.
- Charges: Reassemble, Gauss Round, Ricochet, Double Check, Checkmate.
- Relevant statuses: Overheated, Wildfire, Reassemble, Hypercharged, Full Metal Machinist, and all tool-proc statuses used by the selected level range.

This list is a coverage checklist, not a claim that all names are separate hotbar actions at every level. Some are action replacements or internal actions and must be represented as such.

## Runtime safety requirements

- Keep the semantic planner independent of raw IDs.
- Resolve replacement actions using the live, approved host snapshot/action-adjustment contract; do not assume a base Action ID remains the executable ID during a proc.
- Include level-sync fixtures (at least levels 30, 35, 52, 58, 66, 80, 90, 92, 94, 96, and 100).
- Include charge-count, cooldown, status-duration, target-count, GCD remaining, animation-lock, and weave-budget fields before enabling live decisions.
- No profile may be registered as executable until real-data fixtures and adapter tests pass. Synthetic planner tests alone are insufficient.
- Do not fetch data from the game process, inspect process memory, intercept packets, or bypass anti-cheat. Prefer documented game-data sources and approved host APIs.

## Current verified references

- Official Global MCH job guide: https://na.finalfantasyxiv.com/jobguide/machinist/
- XIVAPI v2 search documentation: https://v2.xivapi.com/docs/guides/search/
- XIVAPI v2 version/schema stability documentation: https://v2.xivapi.com/docs/guides/pinning/

The official job guide currently documents the PvE MCH Heat Gauge, 50 Heat Hypercharge cost, five Overheated stacks, Heat Blast/Auto Crossbow branches, Battery Gauge/Automaton Queen, Wildfire, and the level-100 Full Metal Machinist follow-up. The guide is the semantic authority; XIVAPI is the numeric row-ID discovery source. Neither source alone is sufficient to mark the runtime adapter complete.

## Explicit non-claims

- The importer produces review-only Action row candidates; no Action IDs or Status IDs have been approved for runtime use.
- No action-data redistribution license is assumed; the importer marks terms review as required.
- No runtime adapter or in-game action submission is implemented by this document.
- The existing MCH planner remains a host-neutral semantic prototype.
