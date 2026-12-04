'use strict';

const fs = require('fs');

const GROUPS = {
  selenium: {
    headerPattern: /^- \[[ xX]\] Run Selenium E2E tests\b/,
    suites: [
      {
        suite: 'DocsPageTests-Examples',
        label: '`DocsPageTests` (Examples)',
        filter: 'FullyQualifiedName~DocsPageTests&FullyQualifiedName!~ApiPage_',
        multi_tfm: false,
      },
      {
        suite: 'DocsPageTests-Api',
        label: '`DocsPageTests` (API)',
        filter: 'FullyQualifiedName~DocsPageTests&FullyQualifiedName~ApiPage_',
        multi_tfm: false,
      },
      {
        suite: 'CropperDemoTests',
        label: '`CropperDemoTests`',
        filter: 'FullyQualifiedName~CropperDemoTests',
        multi_tfm: false,
      },
      {
        suite: 'SmartChunking-Net6-Net7',
        label: '`BlazorServerSmartChunkingTests` (.NET 6–7)',
        filter: 'FullyQualifiedName~BlazorServerSmartChunkingTests_Net6_Net7',
        multi_tfm: true,
      },
      {
        suite: 'SmartChunking-Net8-Net9',
        label: '`BlazorServerSmartChunkingTests` (.NET 8–9)',
        filter: 'FullyQualifiedName~BlazorServerSmartChunkingTests_Net8_Net9',
        multi_tfm: true,
      },
      {
        suite: 'SmartChunking-Net10-Net11',
        label: '`BlazorServerSmartChunkingTests` (.NET 10–11)',
        filter: 'FullyQualifiedName~BlazorServerSmartChunkingTests_Net10_Net11',
        multi_tfm: true,
      },
    ],
  },
  examples: {
    headerPattern: /^- \[[ xX]\] Run Examples E2E tests\b/,
    suites: [
      {
        suite: 'ExamplesDemo-Net6-To-Net8',
        label: '`ExamplesDemoE2ETests` (.NET 6–8 + MVC .NET 7)',
        filter: 'FullyQualifiedName~ExamplesDemoE2ETests_Net6_To_Net8',
      },
      {
        suite: 'ExamplesDemo-Net9-To-Net11',
        label: '`ExamplesDemoE2ETests` (.NET 9–11)',
        filter: 'FullyQualifiedName~ExamplesDemoE2ETests_Net9_To_Net11',
      },
      {
        suite: 'SmartChunking-Net6-Net7',
        label: '`BlazorServerSmartChunkingTests` (.NET 6–7)',
        filter: 'FullyQualifiedName~BlazorServerSmartChunkingTests_Net6_Net7',
      },
      {
        suite: 'SmartChunking-Net8-Net9',
        label: '`BlazorServerSmartChunkingTests` (.NET 8–9)',
        filter: 'FullyQualifiedName~BlazorServerSmartChunkingTests_Net8_Net9',
      },
      {
        suite: 'SmartChunking-Net10-Net11',
        label: '`BlazorServerSmartChunkingTests` (.NET 10–11)',
        filter: 'FullyQualifiedName~BlazorServerSmartChunkingTests_Net10_Net11',
      },
    ],
  },
};

function resolveSelectedSuites(groupName, eventName, prBody) {
  const group = GROUPS[groupName];
  if (!group) {
    throw new Error(`Unknown E2E group: ${groupName}`);
  }

  if (eventName === 'workflow_dispatch') {
    return group.suites;
  }

  const lines = (prBody || '').replace(/\r\n/g, '\n').split('\n');
  const groupStart = lines.findIndex((line) => group.headerPattern.test(line));
  if (groupStart < 0) {
    return [];
  }

  const mainChecked = /^- \[[xX]\]/.test(lines[groupStart]);
  const subLines = [];

  for (let i = groupStart + 1; i < lines.length; i++) {
    const line = lines[i];
    if (/^-\s*\[[ xX]\]/.test(line) || /^#+\s/.test(line)) {
      break;
    }

    if (/^\s+-\s*\[[ xX]\]/.test(line)) {
      subLines.push(line);
    }
  }

  const checkedSubs = group.suites.filter((entry) =>
    subLines.some((line) => /^\s+-\s*\[[xX]\]/.test(line) && line.includes(entry.label)),
  );

  if (checkedSubs.length > 0) {
    return checkedSubs;
  }

  return mainChecked ? group.suites : [];
}

if (require.main === module) {
  const groupName = process.argv[2];
  const selected = resolveSelectedSuites(groupName, process.env.EVENT_NAME, process.env.PR_BODY);
  const matrix = {
    include: selected.map(({ label: _label, ...entry }) => entry),
  };

  if (process.env.GITHUB_OUTPUT) {
    fs.appendFileSync(process.env.GITHUB_OUTPUT, `has_suites=${selected.length > 0}\n`);
    fs.appendFileSync(process.env.GITHUB_OUTPUT, `matrix=${JSON.stringify(matrix)}\n`);
  }

  console.log(
    `Selected ${groupName} E2E suites (${selected.length}):`,
    selected.map((s) => s.suite).join(', ') || 'none',
  );
}

module.exports = { resolveSelectedSuites };

