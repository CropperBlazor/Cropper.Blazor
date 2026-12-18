export interface StreamableBlobOptions {
  chunkSize?: number;
  onCancel?: () => void;
}

function enqueueChunks(
  controller: ReadableStreamDefaultController<Uint8Array<ArrayBuffer>>,
  chunks: Uint8Array<ArrayBuffer>[],
  chunkSize?: number,
): void {
  for (const chunk of chunks) {
    if (!chunkSize || chunk.byteLength <= chunkSize) {
      controller.enqueue(chunk);
      continue;
    }

    for (let offset = 0; offset < chunk.byteLength; offset += chunkSize) {
      controller.enqueue(chunk.subarray(offset, Math.min(offset + chunkSize, chunk.byteLength)));
    }
  }
}

export function createStreamableBlob(
  input: Uint8Array<ArrayBuffer> | Uint8Array<ArrayBuffer>[],
  options: StreamableBlobOptions = {},
): Blob {
  const chunks = Array.isArray(input) ? input : [input];
  const blob = new Blob(chunks.map((chunk) => chunk.buffer));

  Object.defineProperty(blob, "stream", {
    configurable: true,
    value: () =>
      new ReadableStream<Uint8Array<ArrayBuffer>>({
        start(controller) {
          enqueueChunks(controller, chunks, options.chunkSize);
          controller.close();
        },
        cancel() {
          options.onCancel?.();
        },
      }),
  });

  return blob;
}

export interface TrackedReadableStreamHandle {
  readonly stream: ReadableStream<Uint8Array<ArrayBuffer>>;
  readonly blob: Blob;
  readonly state: {
    canceled: boolean;
    released: boolean;
  };
}

export function createTrackedReadableStream(
  chunks: Uint8Array<ArrayBuffer>[],
): TrackedReadableStreamHandle {
  const state = {
    canceled: false,
    released: false,
  };

  const stream = new ReadableStream<Uint8Array<ArrayBuffer>>({
    start(controller) {
      for (const chunk of chunks) {
        controller.enqueue(chunk);
      }

      controller.close();
    },
    cancel() {
      state.canceled = true;
    },
  });

  const originalGetReader = stream.getReader.bind(stream);
  stream.getReader = ((...args: Parameters<typeof originalGetReader>) => {
    const reader = originalGetReader(...args);
    const originalReleaseLock = reader.releaseLock.bind(reader);

    reader.releaseLock = () => {
      state.released = true;
      originalReleaseLock();
    };

    return reader;
  }) as typeof stream.getReader;

  const blob = new Blob(chunks.map((chunk) => chunk.buffer));
  Object.defineProperty(blob, "stream", {
    configurable: true,
    value: () => stream,
  });

  return { stream, blob, state };
}

export function createStreamableFile(
  bytes: Uint8Array<ArrayBuffer>,
  fileName = "sample.bin",
  type = "application/octet-stream",
): File {
  const file = new File([bytes], fileName, { type });

  Object.defineProperty(file, "stream", {
    configurable: true,
    value: () =>
      new ReadableStream<Uint8Array<ArrayBuffer>>({
        start(controller) {
          controller.enqueue(bytes);
          controller.close();
        },
      }),
  });

  return file;
}
