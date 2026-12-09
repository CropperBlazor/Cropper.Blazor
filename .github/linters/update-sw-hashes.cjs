'use strict';

const crypto = require('crypto');
const fs = require('fs');
const path = require('path');

const wwwrootDir = path.resolve(process.argv[2] || '.');
const manifestPath = path.join(wwwrootDir, 'service-worker-assets.js');

if (!fs.existsSync(manifestPath)) {
  throw new Error(`service-worker-assets.js not found at ${manifestPath}`);
}

const raw = fs.readFileSync(manifestPath, 'utf8');
const match = raw.match(/self\.assetsManifest\s*=\s*(\{[\s\S]*\})\s*;?/);
if (!match) {
  throw new Error('Could not parse self.assetsManifest JSON payload.');
}

const manifest = JSON.parse(match[1]);
let updatedCount = 0;

for (const asset of manifest.assets || []) {
  const assetPath = path.join(wwwrootDir, asset.url);
  if (!fs.existsSync(assetPath)) {
    continue;
  }

  const hash =
    'sha256-' + crypto.createHash('sha256').update(fs.readFileSync(assetPath)).digest('base64');
  if (asset.hash !== hash) {
    console.log(`Updating hash for ${asset.url}`);
    asset.hash = hash;
    updatedCount++;
  }
}

fs.writeFileSync(
  manifestPath,
  `self.assetsManifest = ${JSON.stringify(manifest, null, 2)};\n`,
  'utf8',
);
console.log(`service-worker-assets.js verified (${updatedCount} hash(es) updated).`);

