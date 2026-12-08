#!/usr/bin/env node
/**
 * Fetches the static data pool served by the backend at `/static-data.json` and
 * writes it to src/lib/generated/static-data.json.
 *
 * The backend materializes the pool from the classes decorated with
 * [StaticOpenApiData]. Today it carries FileConfigsCatalog (the limits declared
 * by each [FileConfig]) and FileContentTypesCatalog. The JSON is committed, so
 * the app makes no network call at runtime — refresh it with `pnpm generate`
 * whenever the backend changes those declarations.
 *
 * Usage:
 *   node scripts/generate-static-data.mjs [--url http://localhost:5130]
 */

import { mkdirSync, writeFileSync } from "node:fs";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = dirname(fileURLToPath(import.meta.url));

const args = process.argv.slice(2);
const urlFlagIndex = args.indexOf("--url");
const baseUrl =
  urlFlagIndex !== -1 && args[urlFlagIndex + 1]
    ? args[urlFlagIndex + 1]
    : "http://localhost:5130";

const endpoint = `${baseUrl}/static-data.json`;
const outputPath = resolve(__dirname, "../src/lib/generated/static-data.json");

console.log(`Fetching static data from ${endpoint}...`);

let data;

try {
  const response = await fetch(endpoint);
  if (!response.ok) {
    throw new Error(`HTTP ${response.status}: ${response.statusText}`);
  }
  data = await response.json();
} catch (err) {
  console.error(`Failed to fetch from ${endpoint}:`);
  console.error(err.message);
  console.error(
    "Make sure the API is running in Development (make run) — the endpoint is only mapped there.",
  );
  process.exit(1);
}

// Un pool vacío significa que el backend no encontró ningún builder: escribirlo
// dejaría el catálogo sin claves y los lookups fallarían en runtime con un
// mensaje que no explica la causa. Es mejor cortar acá.
const keys = Object.keys(data ?? {});
if (keys.length === 0) {
  console.error(`${endpoint} returned an empty pool. Nothing was written.`);
  process.exit(1);
}

mkdirSync(dirname(outputPath), { recursive: true });
writeFileSync(outputPath, `${JSON.stringify(data, null, 2)}\n`, "utf-8");

console.log(`Generated ${outputPath}`);
for (const key of keys) {
  const entries = Object.keys(
    data[key]?.configs ?? data[key]?.entries ?? data[key] ?? {},
  );
  console.log(`  ${key}: ${entries.length} entradas`);
}
