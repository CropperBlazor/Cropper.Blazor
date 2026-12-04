import { vi, type Mock } from "vitest";
import { createStreamableBlob } from "./mockStreams";

export interface ObjectUrlStubHandle {
  readonly createObjectURL: Mock<(obj: Blob | MediaSource) => string>;
  readonly revokeObjectURL: Mock<(url: string) => void>;
  readonly activeUrls: Set<string>;
  restore(): void;
}

export function stubObjectUrls(
  urlOrFactory: string | (() => string) = "blob:http://localhost/mock-url",
): ObjectUrlStubHandle {
  const previousCreate = URL.createObjectURL;
  const previousRevoke = URL.revokeObjectURL;
  const activeUrls = new Set<string>();

  const createObjectURL = vi.fn((_obj: Blob | MediaSource) => {
    const url = typeof urlOrFactory === "function" ? urlOrFactory() : urlOrFactory;
    activeUrls.add(url);
    return url;
  });

  const revokeObjectURL = vi.fn((url: string) => {
    activeUrls.delete(url);
  });

  URL.createObjectURL = createObjectURL;
  URL.revokeObjectURL = revokeObjectURL;

  return {
    createObjectURL,
    revokeObjectURL,
    activeUrls,
    restore() {
      URL.createObjectURL = previousCreate;
      URL.revokeObjectURL = previousRevoke;
    },
  };
}

export interface AnimationFrameStubHandle {
  readonly requestAnimationFrame: Mock<(callback: FrameRequestCallback) => number>;
  readonly cancelAnimationFrame: Mock<(handle: number) => void>;
  flushAll(timestamp?: number): void;
  pendingCount(): number;
  restore(): void;
}

export function stubAnimationFrame(): AnimationFrameStubHandle {
  const previousRaf = globalThis.requestAnimationFrame;
  const previousCancelRaf = globalThis.cancelAnimationFrame;
  const queued = new Map<number, FrameRequestCallback>();
  let nextHandle = 1;

  const requestAnimationFrame = vi.fn((callback: FrameRequestCallback) => {
    const handle = nextHandle++;
    queued.set(handle, callback);
    return handle;
  });

  const cancelAnimationFrame = vi.fn((handle: number) => {
    queued.delete(handle);
  });

  globalThis.requestAnimationFrame = requestAnimationFrame;
  globalThis.cancelAnimationFrame = cancelAnimationFrame;

  return {
    requestAnimationFrame,
    cancelAnimationFrame,
    flushAll(timestamp = 16) {
      while (queued.size > 0) {
        const entries = Array.from(queued.entries());
        queued.clear();

        for (const [, callback] of entries) {
          callback(timestamp);
        }
      }
    },
    pendingCount() {
      return queued.size;
    },
    restore() {
      globalThis.requestAnimationFrame = previousRaf;
      globalThis.cancelAnimationFrame = previousCancelRaf;
    },
  };
}

export interface MockCanvasOptions {
  blob?: Blob | null;
  throwOnToBlob?: unknown;
  width?: number;
  height?: number;
}

export function createMockCanvas(options: MockCanvasOptions = {}): HTMLCanvasElement {
  const { width = 10, height = 10, throwOnToBlob } = options;
  const canvas = document.createElement("canvas");
  canvas.width = width;
  canvas.height = height;

  const defaultBlob =
    options.blob !== undefined ? options.blob : createStreamableBlob(new Uint8Array([1]));

  canvas.toBlob = vi.fn((callback: BlobCallback) => {
    if (throwOnToBlob !== undefined) {
      throw throwOnToBlob;
    }

    callback(defaultBlob);
  });

  return canvas;
}
