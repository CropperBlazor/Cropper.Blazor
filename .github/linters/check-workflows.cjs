'use strict';

const fs = require('fs');
const path = require('path');
const { spawnSync } = require('child_process');

const repoRoot = path.resolve(__dirname, '..', '..');
const workflowsDir = path.join(repoRoot, '.github', 'workflows');
const actionsDir = path.join(repoRoot, '.github', 'actions');
const errors = [];

function validateCommonYamlRules(content, filePath) {
  const relPath = path.relative(repoRoot, filePath);
  if (!content.startsWith('---')) {
    errors.push(`${relPath}: missing '---' document-start marker.`);
  }

  if (/(?<!\r)\n/.test(content)) {
    errors.push(`${relPath}: expected CRLF line endings per .yaml-lint.yml.`);
  }

  const lines = content.replace(/\r\n/g, '\n').split('\n');
  let inRunBlock = false;
  let runIndent = 0;

  for (let i = 0; i < lines.length; i++) {
    const raw = lines[i];
    const lineNo = i + 1;
    const trimmed = raw.trim();
    const indent = raw.length - raw.trimStart().length;

    if (/^\t/.test(raw)) {
      errors.push(`${relPath}:${lineNo}: tab indentation is not allowed in YAML.`);
    }

    if (inRunBlock && trimmed.length > 0 && indent <= runIndent) {
      inRunBlock = false;
    }

    const runInline = /^(\s*)run:\s*(.*)$/.exec(raw);
    if (runInline) {
      const value = runInline[2].trim();
      if (value === '|' || value === '>' || value === '|-' || value === '>-') {
        inRunBlock = true;
        runIndent = runInline[1].length;
        continue;
      }

      if (/\$\{\{\s*(inputs\.|github\.event\.|needs\.|matrix\.)/.test(value)) {
        errors.push(`${relPath}:${lineNo}: avoid interpolating dynamic expressions directly in 'run:'; pass via 'env:' instead.`);
      }
      continue;
    }

    if (inRunBlock && /\$\{\{\s*(inputs\.|github\.event\.|needs\.|matrix\.)/.test(raw)) {
      errors.push(`${relPath}:${lineNo}: avoid interpolating dynamic expressions directly in 'run:' block; pass via 'env:' instead.`);
    }
  }

  return lines;
}

function parseWorkflowStructure(content, filePath) {
  const relPath = path.relative(repoRoot, filePath);
  const lines = validateCommonYamlRules(content, filePath);
  let inJobs = false;
  let currentJob = null;
  const jobs = new Map();
  let inNeedsList = false;

  for (let i = 0; i < lines.length; i++) {
    const raw = lines[i];
    const lineNo = i + 1;

    if (/^jobs:\s*$/.test(raw)) {
      inJobs = true;
      currentJob = null;
      inNeedsList = false;
      continue;
    }

    if (inJobs && /^[a-zA-Z0-9_-]+:/.test(raw)) {
      inJobs = false;
      currentJob = null;
      inNeedsList = false;
      continue;
    }

    if (!inJobs) {
      continue;
    }

    const jobMatch = /^  ([a-zA-Z0-9_-]+):\s*$/.exec(raw);
    if (jobMatch) {
      currentJob = jobMatch[1];
      if (jobs.has(currentJob)) {
        errors.push(`${relPath}:${lineNo}: duplicate job '${currentJob}'.`);
      }

      jobs.set(currentJob, { lineNo, needs: [], localUses: [] });
      inNeedsList = false;
      continue;
    }

    if (!currentJob) {
      continue;
    }

    const jobInfo = jobs.get(currentJob);

    const inlineNeeds = /^    needs:\s*(.+)$/.exec(raw);
    if (inlineNeeds) {
      inNeedsList = false;
      const val = inlineNeeds[1].trim();
      if (val.startsWith('[') && val.endsWith(']')) {
        val
          .slice(1, -1)
          .split(',')
          .map((s) => s.trim().replace(/^['"]|['"]$/g, ''))
          .filter(Boolean)
          .forEach((n) => jobInfo.needs.push({ target: n, lineNo }));
      } else if (val) {
        jobInfo.needs.push({ target: val.replace(/^['"]|['"]$/g, ''), lineNo });
      }
      continue;
    }

    if (/^    needs:\s*$/.test(raw)) {
      inNeedsList = true;
      continue;
    }

    if (inNeedsList) {
      const listItem = /^      -\s+([a-zA-Z0-9_-]+)\s*$/.exec(raw);
      if (listItem) {
        jobInfo.needs.push({ target: listItem[1], lineNo });
        continue;
      }

      if (!/^\s*$/.test(raw) && !/^\s*#/.test(raw)) {
        inNeedsList = false;
      }
    }

    const localUse = /^\s+uses:\s+(\.\/\.github\/workflows\/[^\s#]+)/.exec(raw);
    if (localUse) {
      jobInfo.localUses.push({ target: localUse[1], lineNo });
    }
  }

  for (const [jobName, info] of jobs.entries()) {
    for (const need of info.needs) {
      if (!jobs.has(need.target)) {
        errors.push(
          `${relPath}:${need.lineNo}: job '${jobName}' needs '${need.target}' which does not exist in this workflow.`,
        );
      }
    }

    for (const localUse of info.localUses) {
      const resolved = path.resolve(repoRoot, localUse.target);
      if (!fs.existsSync(resolved)) {
        errors.push(
          `${relPath}:${localUse.lineNo}: local reusable workflow '${localUse.target}' does not exist.`,
        );
      }
    }
  }
}

const workflowFiles = fs
  .readdirSync(workflowsDir)
  .filter((name) => name.endsWith('.yml') || name.endsWith('.yaml'))
  .map((name) => path.join(workflowsDir, name));

for (const file of workflowFiles) {
  parseWorkflowStructure(fs.readFileSync(file, 'utf8'), file);
}

const actionFiles = [];
if (fs.existsSync(actionsDir)) {
  for (const entry of fs.readdirSync(actionsDir, { withFileTypes: true })) {
    if (!entry.isDirectory()) {
      continue;
    }

    for (const candidate of ['action.yml', 'action.yaml']) {
      const candidatePath = path.join(actionsDir, entry.name, candidate);
      if (fs.existsSync(candidatePath)) {
        actionFiles.push(candidatePath);
      }
    }
  }
}

for (const file of actionFiles) {
  validateCommonYamlRules(fs.readFileSync(file, 'utf8'), file);
}

// Run native actionlint if available on PATH or in ~/.local/workflow-linters
const homeDir = process.env.HOME || process.env.USERPROFILE || '';
const candidateBinaries = [
  'actionlint',
  path.join(homeDir, '.local', 'workflow-linters', process.platform === 'win32' ? 'actionlint.exe' : 'actionlint'),
];

for (const bin of candidateBinaries) {
  const probe = spawnSync(bin, ['-version'], { encoding: 'utf8', shell: false });
  if (probe.status === 0) {
    const lint = spawnSync(bin, ['-color'], { cwd: repoRoot, encoding: 'utf8', shell: false });
    if (lint.status !== 0) {
      errors.push(`actionlint failed:\n${lint.stdout || ''}${lint.stderr || ''}`);
    }
    break;
  }
}

if (errors.length > 0) {
  console.error('GitHub Workflows & YAML validation failed:\n' + errors.join('\n'));
  process.exit(1);
}

console.log(
  `Validated ${workflowFiles.length} GitHub Actions workflow file(s) and ${actionFiles.length} composite action file(s) with zero errors.`,
);

