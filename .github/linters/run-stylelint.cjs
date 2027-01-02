"use strict";

const fs = require("fs");
const path = require("path");
const { spawnSync } = require("child_process");

const pathDirs = (process.env.PATH || "").split(path.delimiter).filter(Boolean);
const stylelintBinDir = pathDirs.find(
  (dir) =>
    fs.existsSync(path.join(dir, "..", "stylelint", "package.json")) &&
    fs.existsSync(path.join(dir, "..", "stylelint-config-standard", "package.json")),
);

if (!stylelintBinDir) {
  console.error("Could not locate stylelint and stylelint-config-standard in PATH.");
  process.exit(1);
}

const configBasedir = path.resolve(stylelintBinDir, "..");
const stylelintBin = path.join(configBasedir, "stylelint", "bin", "stylelint.mjs");

const args = [
  stylelintBin,
  "--config",
  ".github/linters/.stylelintrc.json",
  "--config-basedir",
  configBasedir,
  "src/Cropper.Blazor/Client/**/*.css",
  "src/Cropper.Blazor/Client/**/*.scss",
  "src/Cropper.Blazor/Cropper.Blazor/**/*.css",
  "examples/Cropper.Blazor.Demo.Shared/**/*.css",
  "--ignore-pattern",
  "**/*.min.css",
  "--ignore-pattern",
  "**/Cropper.Blazor.Client.css",
  "--ignore-pattern",
  "**/bin/**",
  "--ignore-pattern",
  "**/obj/**",
  "--ignore-pattern",
  "**/node_modules/**",
  "--ignore-pattern",
  "**/coverage/**",
];

const result = spawnSync(process.execPath, args, { stdio: "inherit" });
process.exit(result.status ?? 1);
