import { vi, type Mock } from "vitest";
import type { CropperBlazor as CropperComponentBaseTypes } from "../../Cropper.Blazor/Cropper/types/components/cropper-component-base.custom";
import type { CropperBlazor as CroppedCanvasReceiverTypes } from "../../Cropper.Blazor/Cropper/types/components/cropped-canvas-receiver.custom";
import type { CropperBlazor as ImageReceiverTypes } from "../../Cropper.Blazor/Cropper/types/components/image-receiver.custom";
import type { CropperBlazor as DotNetTypes } from "../../Cropper.Blazor/Cropper/types/global/dotnet-global.custom";

export type MockDotNetMethodFn<T> = Mock<
  (methodName: keyof T, ...args: unknown[]) => Promise<unknown>
>;

export type MockDotNetObjectReference<T> = DotNetTypes.Global.DotNetObjectReference<T> & {
  readonly invokeMethodAsync: MockDotNetMethodFn<T>;
};

export type MockImageReceiver =
  MockDotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>;
export type MockCanvasReceiver =
  MockDotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>;
export type MockCropperComponentReceiver =
  MockDotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>;

export function createMockDotNetReceiver<T>(
  implementation: (methodName: keyof T, ...args: unknown[]) => Promise<unknown> = async () =>
    undefined,
): MockDotNetObjectReference<T> {
  return {
    invokeMethodAsync: vi.fn(implementation),
  };
}

export function createMockImageReceiver(
  implementation: (
    methodName: keyof ImageReceiverTypes.Components.ImageReceiver,
    ...args: unknown[]
  ) => Promise<unknown> = async () => true,
): MockImageReceiver {
  return createMockDotNetReceiver<ImageReceiverTypes.Components.ImageReceiver>(implementation);
}

export function createMockCanvasReceiver(
  implementation: (
    methodName: keyof CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver,
    ...args: unknown[]
  ) => Promise<unknown> = async () => undefined,
): MockCanvasReceiver {
  return createMockDotNetReceiver<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>(
    implementation,
  );
}

export function createMockCropperComponentReceiver(
  implementation: (
    methodName: keyof CropperComponentBaseTypes.Components.ICropperComponentBase,
    ...args: unknown[]
  ) => Promise<unknown> = async () => undefined,
): MockCropperComponentReceiver {
  return createMockDotNetReceiver<CropperComponentBaseTypes.Components.ICropperComponentBase>(
    implementation,
  );
}

export interface MockStreamReferenceOptions {
  includeStream?: boolean;
  failWith?: unknown;
}

export function createMockStreamReference(
  input: Uint8Array[] | ArrayBuffer = new ArrayBuffer(0),
  options: MockStreamReferenceOptions = {},
): DotNetTypes.Global.DotNetStreamReference {
  const { includeStream = Array.isArray(input), failWith } = options;
  const chunks = Array.isArray(input) ? input : [new Uint8Array(input)];
  const buffer = Array.isArray(input) ? new ArrayBuffer(0) : input;

  const streamRef: DotNetTypes.Global.DotNetStreamReference = {
    arrayBuffer: vi.fn(async () => {
      if (failWith !== undefined) {
        throw failWith;
      }

      return buffer;
    }),
  };

  if (includeStream) {
    streamRef.stream = vi.fn(async () => {
      if (failWith !== undefined) {
        throw failWith;
      }

      return new ReadableStream<Uint8Array>({
        start(controller) {
          for (const chunk of chunks) {
            controller.enqueue(chunk);
          }

          controller.close();
        },
      });
    });
  }

  return streamRef;
}

export interface MockDotNetGlobalHandle {
  readonly createJSObjectReference: Mock<
    (jsObject: unknown) => { __jsObjectId: number; value: unknown }
  >;
  readonly disposeJSObjectReference: Mock<(jsObjectReference: { __jsObjectId: number }) => void>;
  readonly invokeMethodAsync: Mock<
    (assemblyName: string, methodIdentifier: string, ...args: unknown[]) => Promise<unknown>
  >;
  restore(): void;
}

export function installMockDotNetGlobal(): MockDotNetGlobalHandle {
  const globalRecord = globalThis as unknown as Record<string, unknown>;
  const previousDotNet = globalRecord.DotNet;
  let nextObjectId = 1;

  const createJSObjectReference = vi.fn((jsObject: unknown) => ({
    __jsObjectId: nextObjectId++,
    value: jsObject,
  }));
  const disposeJSObjectReference = vi.fn();
  const invokeMethodAsync = vi.fn(async () => undefined);

  globalRecord.DotNet = {
    createJSObjectReference,
    disposeJSObjectReference,
    invokeMethodAsync,
  };

  return {
    createJSObjectReference,
    disposeJSObjectReference,
    invokeMethodAsync,
    restore() {
      if (previousDotNet === undefined) {
        delete globalRecord.DotNet;
      } else {
        globalRecord.DotNet = previousDotNet;
      }
    },
  };
}
