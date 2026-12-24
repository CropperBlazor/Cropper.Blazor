'use strict';

const fs = require('fs');
const path = require('path');
const zlib = require('zlib');

const repoRoot = path.resolve(__dirname, '..', '..');
const releaseDir = process.argv[2]
  ? path.resolve(process.argv[2])
  : path.join(repoRoot, 'src', 'Cropper.Blazor', 'Cropper.Blazor', 'bin', 'Release');

const netVersions = ['6.0', '7.0', '8.0', '9.0', '10.0', '11.0'];

const requiredManifestKeys = [
  'cropperJsInterop.min.js',
  'cropper.min.js',
  'blob-helper.d.ts',
  'cropperJsInterop.d.ts',
  'cropper-url-image-helper.d.ts',
];

const requiredNupkgEntries = [
  'staticwebassets/cropper.min.js',
  'staticwebassets/cropperJsInterop.min.js',
  'staticwebassets/blob-helper.d.ts',
  'staticwebassets/cropperJsInterop.d.ts',
  'staticwebassets/cropper-url-image-helper.d.ts',
  'build/Microsoft.AspNetCore.StaticWebAssets.targets',
  'NuGet_README.md',
  'LICENSE',
  'NuGet.png',
  ...netVersions.map((v) => `lib/net${v}/Cropper.Blazor.dll`),
  ...netVersions.map((v) => `lib/net${v}/Cropper.Blazor.xml`),
];

function readZipEntries(zipPath) {
  const buf = fs.readFileSync(zipPath);
  const minEocdSize = 22;
  const maxSearchStart = Math.max(0, buf.length - 65557);

  let eocdOffset = -1;
  for (let pos = buf.length - minEocdSize; pos >= maxSearchStart; pos--) {
    if (buf.readUInt32LE(pos) === 0x06054b50) {
      eocdOffset = pos;
      break;
    }
  }

  if (eocdOffset === -1) {
    throw new Error(`Invalid ZIP archive (missing End of Central Directory): ${zipPath}`);
  }

  const cdSize = buf.readUInt32LE(eocdOffset + 12);
  const cdOffset = buf.readUInt32LE(eocdOffset + 16);
  const cdEnd = cdOffset + cdSize;

  if (cdEnd > buf.length) {
    throw new Error(`Corrupt ZIP central directory bounds in ${zipPath}`);
  }

  const entries = new Map();
  let offset = cdOffset;
  while (offset < cdEnd) {
    if (buf.readUInt32LE(offset) !== 0x02014b50) {
      throw new Error(`Invalid ZIP central directory header at byte ${offset} in ${zipPath}`);
    }

    const compressionMethod = buf.readUInt16LE(offset + 10);
    const compressedSize = buf.readUInt32LE(offset + 20);
    const nameLen = buf.readUInt16LE(offset + 28);
    const extraLen = buf.readUInt16LE(offset + 30);
    const commentLen = buf.readUInt16LE(offset + 32);
    const localHeaderOffset = buf.readUInt32LE(offset + 42);
    const name = buf
      .toString('utf8', offset + 46, offset + 46 + nameLen)
      .replace(/\\/g, '/');

    entries.set(name, { compressionMethod, compressedSize, localHeaderOffset });
    offset += 46 + nameLen + extraLen + commentLen;
  }

  return { buf, entries };
}

function readZipEntryContent(buf, entryName, meta) {
  const { compressionMethod, compressedSize, localHeaderOffset } = meta;
  if (buf.readUInt32LE(localHeaderOffset) !== 0x04034b50) {
    throw new Error(`Invalid ZIP local file header for ${entryName}`);
  }

  const localNameLen = buf.readUInt16LE(localHeaderOffset + 26);
  const localExtraLen = buf.readUInt16LE(localHeaderOffset + 28);
  const dataStart = localHeaderOffset + 30 + localNameLen + localExtraLen;
  const compressedSlice = buf.subarray(dataStart, dataStart + compressedSize);

  if (compressionMethod === 0) {
    return compressedSlice.toString('utf8');
  }

  if (compressionMethod === 8) {
    return zlib.inflateRawSync(compressedSlice).toString('utf8');
  }

  throw new Error(`Unsupported ZIP compression method ${compressionMethod} for ${entryName}`);
}

const errors = [];

for (const netVersion of netVersions) {
  const jsonPath = path.join(
    releaseDir,
    `net${netVersion}`,
    'Cropper.Blazor.staticwebassets.runtime.json',
  );

  if (!fs.existsSync(jsonPath)) {
    errors.push(`File ${jsonPath} does not exist for .NET ${netVersion}.`);
    continue;
  }

  const manifest = JSON.parse(fs.readFileSync(jsonPath, 'utf8'));
  const children = manifest && manifest.Root && manifest.Root.Children;
  for (const key of requiredManifestKeys) {
    if (!children || !Object.prototype.hasOwnProperty.call(children, key)) {
      errors.push(`For .NET ${netVersion}: Key '${key}' does not exist.`);
    }
  }
}

if (!fs.existsSync(releaseDir)) {
  errors.push(`Release directory not found: ${releaseDir}`);
} else {
  const nupkgFile = fs
    .readdirSync(releaseDir)
    .find((name) => /^Cropper\.Blazor\..+\.nupkg$/i.test(name));

  if (!nupkgFile) {
    errors.push(`NuGet package not found in ${releaseDir}.`);
  } else {
    const nupkgPath = path.join(releaseDir, nupkgFile);
    const { buf, entries } = readZipEntries(nupkgPath);

    for (const required of requiredNupkgEntries) {
      if (!entries.has(required)) {
        errors.push(`Missing expected NuGet entry: ${required}`);
      }
    }

    const unexpectedMaps = Array.from(entries.keys()).filter((entry) =>
      /^staticwebassets\/.*\.map$/i.test(entry),
    );
    for (const mapEntry of unexpectedMaps) {
      errors.push(`Unexpected source map file found in NuGet staticwebassets/: ${mapEntry}`);
    }

    const minJsEntries = Array.from(entries.entries()).filter(([entry]) =>
      /^staticwebassets\/cropper.*\.min\.js$/i.test(entry),
    );
    for (const [entryName, meta] of minJsEntries) {
      const content = readZipEntryContent(buf, entryName, meta);
      if (content.includes('//# sourceMappingURL=data:')) {
        errors.push(`Inline data-URI source map found in NuGet entry: ${entryName}`);
      }
    }

    if (errors.length === 0) {
      console.log(
        `Verified all staticwebassets runtime manifests (.NET ${netVersions.join(', ')}) and ${requiredNupkgEntries.length} expected entries in ${nupkgPath}.`,
      );
    }
  }
}

if (errors.length > 0) {
  console.error('NuGet package verification failed:\n' + errors.join('\n'));
  process.exit(1);
}

