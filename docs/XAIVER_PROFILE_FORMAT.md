# Xaiver job profile format

Xaiver accepts independently authored, versioned JSON documents. The loader converts declarative rules and synthetic regression fixtures into the host-neutral priority evaluator. It never loads executable code or contacts the game client.

## Current format

- Schema version: `1`
- Job: one of the catalog abbreviations in `XaiverAcrRegistry`
- Rules: ordered by descending priority; ties preserve document order
- Each rule: a non-zero action ID, a reason, optional status/toggle/combat/HP/range/resource/gauge predicates
- Regression scenarios: at least one named snapshot and its expected action ID (or `null` when no action is expected)
- Unknown JSON properties are rejected to catch typos and accidental schema drift
- Enum values are represented as strings, for example `"InCombat"`

## Minimal synthetic example

The action ID below is deliberately synthetic and is **not** a real FFXIV skill ID. This example is for loader tests only and must not be used as a job rotation.

```json
{
  "SchemaVersion": 1,
  "Job": "PLD",
  "Name": "Synthetic Example",
  "Version": "0.1.0",
  "Rules": [
    {
      "Name": "fallback",
      "Priority": 10,
      "ActionId": 700001,
      "Reason": "Synthetic fallback rule.",
      "CombatRequirement": "InCombat"
    }
  ],
  "RegressionScenarios": [
    {
      "Name": "fallback-ready",
      "Snapshot": {
        "CapturedAt": "2026-01-01T00:00:00Z",
        "Job": "PLD",
        "InCombat": true,
        "GlobalCooldownRemainingSeconds": 0,
        "Actions": [
          {
            "ActionId": 700001,
            "IsUnlocked": true,
            "IsUsable": true,
            "CooldownRemainingSeconds": 0,
            "Charges": 1,
            "MaximumCharges": 1,
            "IsGlobalCooldown": false
          }
        ],
        "PlayerStatuses": [],
        "TargetStatuses": []
      },
      "Toggles": {},
      "ExpectedActionId": 700001
    }
  ]
}
```

## JSON Schema

The editor-facing schema is published at [`schemas/xaiver-profile-v1.schema.json`](../schemas/xaiver-profile-v1.schema.json). The runtime loader remains authoritative and performs additional semantic checks, including duplicate rule names and duplicate action entries, matching job abbreviations, valid snapshots and expected-action presence.

## Loading and registration

Call `XaiverProfileDocumentLoader.LoadJson(json)`. A successful result contains a `XaiverRotationProfile`; invalid documents return structured errors and no profile. Pass a valid profile to `XaiverAcrRegistry.RegisterProfile` only after reviewing its assumptions. Registration runs every named scenario and marks the job `Prototype`, never `Available`.

A document passing synthetic tests is not proof of correct gameplay behavior. A real job profile still requires independently verified action data, level-sync and patch assumptions, edge-case coverage, intended-client compatibility, and a human review before it can be considered production-ready.

## Explicit non-goals

The format has no executable expressions, scripts, plugins, network references, memory addresses, action submission, target switching, movement commands or host-specific API bindings. Profile JSON is data only.


## Real action-data provenance gate

Real job action IDs must not be guessed or copied from an unlicensed rotation implementation. Before a real profile is authored, each action entry must be paired with a source record containing an HTTPS source URI, retrieval timestamp in UTC, explicit game patch, client distribution, terms/license metadata and a SHA-256 digest. XaiverActionDataCatalog.Validate checks those fields, job/action uniqueness, required level bounds and source references. The catalog validator is a metadata-integrity gate; it does not itself establish that a source is authoritative or that a game action behaves as described. Human review and patch-specific regression fixtures remain required.

Synthetic IDs in tests and examples are explicitly test-only and must never be presented as real game action data.
