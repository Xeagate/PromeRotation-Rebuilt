#!/usr/bin/env node
/**
 * Xaiver Global MCH Status candidate importer.
 *
 * Searches the Global Status sheet by a deliberately small, reviewable list of
 * status names. This is a discovery aid only: row IDs are not approved runtime
 * Status IDs until manually reviewed. Node.js 20+, no external dependencies.
 *
 * Usage:
 *   node tools/global-mch-action-data/import-xivapi-mch-statuses.mjs
 *   node tools/global-mch-action-data/import-xivapi-mch-statuses.mjs --schema <schema-id>
 *   node tools/global-mch-action-data/import-xivapi-mch-statuses.mjs --out ./artifacts/mch-status-candidates.json
 */
import { createHash } from "node:crypto";
import { mkdir, writeFile } from "node:fs/promises";
import { dirname, resolve } from "node:path";

const API = "https://v2.xivapi.com/api";
const DEFAULT_OUT = "artifacts/global-mch-status-candidates.json";
const LANGUAGE = "en";
const STATUS_NAMES = [
  "Overheated",
  "Wildfire",
  "Reassembled",
  "Hypercharged",
  "Full Metal Machinist",
  "Excavator Ready",
  "Chain Saw Ready",
  "Drill Ready",
  "Air Anchor Ready",
];
const USER_AGENT = "Xaiver-Global-MCH-Status-Data-Intake/1.0 (+https://github.com/Xeagate/PromeRotation-Rebuilt)";

function parseArgs(argv) {
  const args = { schema: null, out: DEFAULT_OUT };
  for (let i = 0; i < argv.length; i++) {
    if (argv[i] === "--schema") args.schema = argv[++i] ?? null;
    else if (argv[i] === "--out") args.out = argv[++i] ?? DEFAULT_OUT;
    else if (argv[i] === "--help" || argv[i] === "-h") {
      console.log("Options: --schema <schema-id> --out <path> --help");
      process.exit(0);
    } else throw new Error("Unknown argument: " + argv[i]);
  }
  return args;
}

async function getJson(url) {
  const response = await fetch(url, {
    headers: { "user-agent": USER_AGENT, accept: "application/json" },
    signal: AbortSignal.timeout(30_000),
  });
  const raw = await response.text();
  if (!response.ok) throw new Error("XIVAPI HTTP " + response.status + " for " + url + "\n" + raw.slice(0, 1000));
  try { return { json: JSON.parse(raw), raw }; }
  catch { throw new Error("XIVAPI returned invalid JSON for " + url); }
}

function rowName(row) {
  let value = row?.fields?.Name;
  if (value && typeof value === "object" && "value" in value) value = value.value;
  return value;
}

async function main() {
  const args = parseArgs(process.argv.slice(2));
  const versionUrl = API + "/version";
  const version = (await getJson(versionUrl)).json;
  if (!version || typeof version !== "object") throw new Error("Unexpected /api/version response.");

  const allPages = [];
  const candidates = [];
  let responseSchema = null;
  let responseVersion = null;

  for (const expectedName of STATUS_NAMES) {
    let cursor = null;
    let pages = 0;
    do {
      const url = new URL(API + "/search");
      url.searchParams.set("sheets", "Status");
      url.searchParams.set("fields", "Name");
      url.searchParams.set("limit", "100");
      url.searchParams.set("language", LANGUAGE);
      if (args.schema) url.searchParams.set("schema", args.schema);
      if (cursor) url.searchParams.set("cursor", cursor);
      else url.searchParams.set("query", 'Name="' + expectedName.replaceAll('"', '\\"') + '"');

      const result = await getJson(url);
      const body = result.json;
      if (!Array.isArray(body.results)) throw new Error("Status search omitted results array.");
      if (typeof body.schema !== "string" || !body.schema) throw new Error("Status search omitted schema identifier.");
      if (typeof body.version !== "string" || !body.version) throw new Error("Status search omitted data version.");
      if (args.schema && body.schema !== args.schema) throw new Error("Returned schema differs from requested schema.");
      if (responseSchema && responseSchema !== body.schema) throw new Error("Schema changed during Status import.");
      if (responseVersion && responseVersion !== body.version) throw new Error("Game-data version changed during Status import.");
      responseSchema = body.schema;
      responseVersion = body.version;
      allPages.push({ url: url.toString(), raw: result.raw });

      for (const row of body.results) {
        if (!row || !Number.isInteger(row.row_id)) throw new Error("Malformed Status row: missing integer row_id.");
        const name = rowName(row);
        if (typeof name !== "string" || !name.trim()) throw new Error("Status row " + row.row_id + " has no Name.");
        if (name.trim() !== expectedName) continue;
        candidates.push({ statusId: row.row_id, name: name.trim(), matchedQuery: expectedName, sheet: "Status" });
      }
      cursor = typeof body.next === "string" && body.next ? body.next : null;
      pages++;
      if (pages > 20) throw new Error("Pagination safety limit exceeded for " + expectedName);
    } while (cursor);
  }

  const unique = new Map();
  for (const item of candidates) {
    const previous = unique.get(item.statusId);
    if (previous && previous.name !== item.name) throw new Error("Conflicting names for Status row " + item.statusId);
    unique.set(item.statusId, item);
  }
  const reviewedCandidates = [...unique.values()].sort((a, b) => a.statusId - b.statusId);
  const rawPayload = allPages.map(page => page.raw).join("\n");
  const sha256 = createHash("sha256").update(rawPayload, "utf8").digest("hex");
  const output = {
    manifestVersion: 1,
    reviewStatus: "UNREVIEWED_CANDIDATES",
    source: {
      name: "XIVAPI v2 Global",
      uri: "https://v2.xivapi.com",
      endpoint: "https://v2.xivapi.com/api/search",
      versionEndpoint: versionUrl,
      clientDistribution: "Global",
      language: LANGUAGE,
      gameDataVersion: responseVersion,
      schema: responseSchema,
      retrievedAtUtc: new Date().toISOString(),
      sha256,
      termsReview: "REQUIRED_BEFORE_USE",
      versioningNote: "Search uses the latest enabled game-data release. Schema pinning does not freeze historical game data.",
      apiVersionSnapshot: version,
    },
    query: { sheet: "Status", exactNames: STATUS_NAMES, pages: allPages.length },
    candidates: reviewedCandidates,
    unmatchedNames: STATUS_NAMES.filter(name => !reviewedCandidates.some(item => item.name === name)),
    warnings: [
      "These are exact-name Status sheet search candidates, not approved runtime Status IDs.",
      "A status name may be absent, localized differently, duplicated by context, or not be the status used by the MCH action. Manually verify source, semantics, duration, and application behavior.",
      "This import does not establish Action-to-Status relationships or status stack/refresh semantics.",
      "Do not redistribute imported game data until its applicable terms have been reviewed.",
    ],
  };

  const outputPath = resolve(args.out);
  await mkdir(dirname(outputPath), { recursive: true });
  await writeFile(outputPath, JSON.stringify(output, null, 2) + "\n", "utf8");
  console.log("Wrote " + reviewedCandidates.length + " review-only MCH Status candidates.");
  console.log("Unmatched names: " + output.unmatchedNames.join(", "));
  console.log("Game data version: " + responseVersion);
  console.log("Schema: " + responseSchema);
  console.log("SHA-256: " + sha256);
  console.log("Output: " + outputPath);
  console.log("Status: UNREVIEWED_CANDIDATES (not safe for runtime registration)");
}

main().catch(error => {
  console.error("Xaiver MCH Status import failed: " + error.message);
  process.exitCode = 1;
});
