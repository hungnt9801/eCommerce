#!/usr/bin/env node
/**
 * i18n parity gate (BR-03/BR-04/BR-10).
 *
 * - `vi` and `en` must expose the exact same flattened key set (missing = 0).
 * - Every key must match /^[a-z][a-zA-Z0-9.]*$/ (camelCase, ASCII, dotted).
 * - Every key must live under one of the six namespaces.
 *
 * Pure Node, no dependencies: `pnpm --filter @ecommerce/admin-web run check:i18n`.
 * Exit code 0 when parity holds, non-zero (listing offending keys) otherwise.
 */
import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import process from "node:process";

const here = dirname(fileURLToPath(import.meta.url));
const messagesDir = join(here, "..", "messages");

const NAMESPACES = new Set(["common", "shell", "menu", "auth", "dashboard", "format"]);
const KEY_PATTERN = /^[a-z][a-zA-Z0-9.]*$/;

function flatten(node, prefix = "", out = new Map()) {
  for (const [key, value] of Object.entries(node)) {
    const full = prefix ? `${prefix}.${key}` : key;
    if (value !== null && typeof value === "object" && !Array.isArray(value)) {
      flatten(value, full, out);
    } else {
      out.set(full, value);
    }
  }
  return out;
}

function load(name) {
  const file = join(messagesDir, `${name}.json`);
  return JSON.parse(readFileSync(file, "utf8"));
}

const vi = flatten(load("vi"));
const en = flatten(load("en"));

const problems = [];

for (const [name, catalogue] of [
  ["vi", vi],
  ["en", en],
]) {
  for (const key of catalogue.keys()) {
    if (!KEY_PATTERN.test(key)) {
      problems.push(`${name}.json: key does not match ${KEY_PATTERN}: "${key}"`);
    }
    const namespace = key.split(".")[0];
    if (!NAMESPACES.has(namespace)) {
      problems.push(`${name}.json: unknown namespace "${namespace}" (key "${key}")`);
    }
  }
}

const missingInEn = [...vi.keys()].filter((key) => !en.has(key));
const missingInVi = [...en.keys()].filter((key) => !vi.has(key));

if (missingInEn.length > 0) {
  problems.push(`en.json is missing ${missingInEn.length} key(s) present in vi.json:`);
  for (const key of missingInEn) {
    problems.push(`  - ${key}`);
  }
}

if (missingInVi.length > 0) {
  problems.push(`vi.json is missing ${missingInVi.length} key(s) present in en.json:`);
  for (const key of missingInVi) {
    problems.push(`  - ${key}`);
  }
}

if (problems.length > 0) {
  process.stderr.write(`check:i18n FAILED\n${problems.join("\n")}\n`);
  process.exit(1);
}

process.stdout.write(
  `check:i18n OK - vi ${vi.size} keys = en ${en.size} keys; namespaces: ${[...NAMESPACES].join(", ")}\n`
);
