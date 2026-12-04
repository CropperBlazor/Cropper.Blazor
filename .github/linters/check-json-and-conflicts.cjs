"use strict";

const fs = require("fs");
const path = require("path");

const SKIPPED_DIRS = new Set([
  ".git",
  "node_modules",
  "bin",
  "obj",
  "TestResults",
  "Reports",
  "coverage",
  "examples",
]);

const TEXT_EXTENSIONS = /\.(cs|razor|ts|js|cjs|mjs|json|yml|yaml|html|css|scss|csproj|props|ps1|md)$/i;
const MERGE_CONFLICT_PATTERN = /^(<{7}|={7}|>{7})(\s|$)/m;

let errors = 0;

function walk(dir) {
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    if (SKIPPED_DIRS.has(entry.name)) {
      continue;
    }

    const fullPath = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      walk(fullPath);
      continue;
    }

    if (entry.name.endsWith(".json")) {
      try {
        const rawJson = fs.readFileSync(fullPath, "utf8").replace(/^\uFEFF/, "");
        JSON.parse(rawJson);
      } catch (err) {
        console.error(`Invalid JSON: ${fullPath}: ${err.message}`);
        errors++;
      }
    }

    if (TEXT_EXTENSIONS.test(entry.name)) {
      const text = fs.readFileSync(fullPath, "utf8");
      if (MERGE_CONFLICT_PATTERN.test(text)) {
        console.error(`Git merge conflict marker found: ${fullPath}`);
        errors++;
      }
      if (
        fullPath.includes(`${path.sep}.github${path.sep}workflows${path.sep}`) &&
        /\.(yml|yaml)$/i.test(entry.name) &&
        /(?<!\r)\n/.test(text)
      ) {
        console.error(`Workflow YAML must use CRLF line endings (per .yaml-lint.yml): ${fullPath}`);
        errors++;
      }
    }
  }
}

walk(process.cwd());

if (errors > 0) {
  process.exit(1);
}

console.log("JSON & Git merge-conflict checks passed.");

