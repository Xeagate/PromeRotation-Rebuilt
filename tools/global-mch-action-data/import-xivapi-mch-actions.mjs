#!/usr/bin/env node
/**
 * Xaiver Global MCH candidate importer.
 *
 * Fetches the latest Global XIVAPI Action sheet rows usable by MCH and writes
 * a review-only candidate manifest. It never writes directly into production
 * action catalogs. No third-party packages are required (Node.js 20+).
 *
 * Usage:
 *   node tools/global-mch-action-data/import-xivapi-mch-actions.mjs
 *   node tools/global-mch-action-data/import-xivapi-mch-actions.mjs --schema <schema-id>
 *   node tools/global-mch-action-data/import-xivapi-mch-actions.mjs --out ./artifacts/mch-candidates.json
 */
import { createHash } from "node:crypto";
import { mkdir, writeFile } from "node:fs/promises";
import { dirname, resolve } from "node:path";

const API = "https://v2.xivapi.com/api";
const DEFAULT_OUT = "artifacts/global-mch-action-candidates.json";
const FIELDS = ["Name", "ClassJobLevel", "ClassJobCategory.MCH"];
const JOB_QUERY = "+ClassJobCategory.MCH=true";
const LANGUAGE = "en";
const USER_AGENT = "Xaiver-Global-MCH-Data-Intake/1.1 (+https://github.com/Xeagate/PromeRotation-Rebuilt)";

function argsOf(argv) {
  const args = { schema: null, out: DEFAULT_OUT };
  for (let i = 0; i < argv.length; i++) {
    if (argv[i] === "--schema") args.schema = argv[++i] ?? null;
    else if (argv[i] === "--out") args.out = argv[++i] ?? DEFAULT_OUT;
    else if (argv[i] === "--help" || argv[i] === "-h") {
      console.log("Options: --schema <schema-id> --out <path> --help");
      process.exit(0);
    } else {
      throw new Error("Unknown argument: " + argv[i]);
    }
  }
  return args;
}

async function getJson(url) {
  const response = await fetch(url, {
    headers: { "user-agent": USER_AGENT, accept: "application/json" },
    signal: AbortSignal.timeout(30_000),
  });
  const body = await response.text();
  if (!response.ok) {
    throw new Error("XIVAPI returned HTTP " + response.status + " for " + url + "\n" + body.slice(0, 1000));
  }
  try {
    return { json: JSON.parse(body), raw: body };
  } catch {
    throw new Error("XIVAPI returned invalid JSON for " + url);
  }
}

function readNested(value, path) {
  let current = value;
  for (const part of path.split(".")) {
    if (current && typeof current === "object" && "fields" in current &&
        current.fields && typeof current.fields === "object" && !(part in current)) {
      current = current.fields;
    }
    current = current?.[part];
  }
  if (current && typeof current === "object" && "value" in current) return current.value;
  return current;
}

function normalizeRow(row) {
  if (!row || !Number.isInteger(row.row_id) || !row.fields || typeof row.fields !== "object") {
    throw new Error("Unexpected Action row shape; expected row_id and fields.");
  }
  const name = readNested(row, "fields.Name");
  const level = readNested(row, "fields.ClassJobLevel");
  const mch = readNested(row, "fields.ClassJobCategory.MCH");
  // The Action sheet contains unnamed, non-player-facing rows. Keep their IDs
  // quarantined for review rather than silently inventing a usable action name.
  const hasUsableName = typeof name === "string" && name.trim().length > 0;
  if (!Number.isInteger(level) || level < 0 || level > 100) {
    throw new Error("Action row " + row.row_id + " has invalid ClassJobLevel: " + String(level));
  }
  if (mch !== true && mch !== 1) {
    throw new Error("Action row " + row.row_id + " did not confirm ClassJobCategory.MCH=true.");
  }
  return {
    actionId: row.row_id,
    job: "MCH",
    name: hasUsableName ? name.trim() : null,
    requiredLevel: level,
    levelReviewRequired: level === 0,
    nameReviewRequired: !hasUsableName,
  };
}

async function main() {
  const args = argsOf(process.argv.slice(2));
  const versionUrl = API + "/version";
  const versionResult = await getJson(versionUrl);
  const versionInfo = versionResult.json;
  if (!versionInfo || typeof versionInfo !== "object") {
    throw new Error("Unexpected /api/version response shape.");
  }

  const pages = [];
  const candidates = [];
  let cursor = null;
  let responseSchema = null;
  let responseVersion = null;
  let pageCount = 0;

  do {
    const url = new URL(API + "/search");
    url.searchParams.set("sheets", "Action");
    url.searchParams.set("fields", FIELDS.join(","));
    url.searchParams.set("limit", "500");
    url.searchParams.set("language", LANGUAGE);
    // Keep language and schema stable across every cursor page.
    if (args.schema) url.searchParams.set("schema", args.schema);
    if (cursor) {
      url.searchParams.set("cursor", cursor);
    } else {
      url.searchParams.set("query", JOB_QUERY);
    }

    const result = await getJson(url);
    const body = result.json;
    if (!Array.isArray(body.results)) throw new Error("Unexpected /api/search response: missing results array.");
    if (typeof body.schema !== "string" || !body.schema) {
      throw new Error("Search response omitted schema identifier; refusing unpinned-schema import.");
    }
    if (typeof body.version !== "string" || !body.version) {
      throw new Error("Search response omitted data version identifier.");
    }
    if (args.schema && body.schema !== args.schema) {
      throw new Error("XIVAPI returned schema " + body.schema + " instead of requested schema " + args.schema);
    }
    if (responseSchema && responseSchema !== body.schema) throw new Error("Schema changed during pagination.");
    if (responseVersion && responseVersion !== body.version) throw new Error("Game data version changed during pagination.");
    responseSchema = body.schema;
    responseVersion = body.version;

    pages.push({ url: url.toString(), raw: result.raw });
    for (const row of body.results) candidates.push(normalizeRow(row));
    cursor = typeof body.next === "string" && body.next ? body.next : null;
    pageCount++;
    if (pageCount > 100) throw new Error("Pagination safety limit exceeded.");
  } while (cursor);

  const seen = new Set();
  for (const item of candidates) {
    if (seen.has(item.actionId)) throw new Error("Duplicate MCH Action row ID: " + item.actionId);
    seen.add(item.actionId);
  }
  candidates.sort((a, b) => a.actionId - b.actionId);

  const retrievedAt = new Date().toISOString();
  const rawPayload = pages.map(page => page.raw).join("\n");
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
      retrievedAtUtc: retrievedAt,
      sha256,
      termsReview: "REQUIRED_BEFORE_USE",
      versioningNote: "XIVAPI search uses the latest enabled game-data release; the search version parameter does not select historical sheet data. Schema may be pinned. Re-run and diff after patches.",
      apiVersionSnapshot: versionInfo,
    },
    query: {
      sheets: "Action",
      filter: JOB_QUERY,
      fields: FIELDS,
      language: LANGUAGE,
      pages: pageCount,
    },
    candidates,
    reviewFlags: {
      zeroLevelActionIds: candidates.filter(item => item.levelReviewRequired).map(item => item.actionId),
      zeroLevelRequiresManualClassification: true,
      unnamedActionIds: candidates.filter(item => item.nameReviewRequired).map(item => item.actionId),
      unnamedRequiresManualClassification: true,
    },
    warnings: [
      "Action ClassJobLevel=0 is retained only as an explicitly flagged candidate. It is not proof of level 0 availability, executable status, or valid job ownership; manually classify and exclude irrelevant rows.",
      "Unnamed Action rows are preserved with name=null and flagged for manual review. They must be excluded from any approved action catalog unless independently verified; do not fabricate names.",
      "Candidate row_id values are not approved production Action IDs until each row is manually reviewed against the official Global job guide and the exact client/game-data version.",
      "This import does not discover Status IDs, action replacement IDs, recast groups, charge behavior, or runtime action adjustments.",
      "Do not redistribute imported game data until its applicable terms have been reviewed.",
      "XIVAPI search uses the latest enabled game-data release; schema pinning does not freeze historical game data.",
    ],
  };

  const outputPath = resolve(args.out);
  await mkdir(dirname(outputPath), { recursive: true });
  await writeFile(outputPath, JSON.stringify(output, null, 2) + "\n", "utf8");
  console.log("Wrote " + candidates.length + " review-only MCH Action candidates.");
  console.log("Action rows requiring zero-level review: " + output.reviewFlags.zeroLevelActionIds.length);
  console.log("Action rows requiring missing-name review: " + output.reviewFlags.unnamedActionIds.length);
  console.log("Game data version: " + responseVersion);
  console.log("Schema: " + responseSchema);
  console.log("SHA-256: " + sha256);
  console.log("Output: " + outputPath);
  console.log("Status: UNREVIEWED_CANDIDATES (not safe for runtime registration)");
}

main().catch(error => {
  console.error("Xaiver MCH import failed: " + error.message);
  process.exitCode = 1;
});
