/**
 * Represents the global DotNet object exposed by Blazor.
 * Used to invoke .NET methods from JavaScript.
 */
export namespace CropperBlazor.Global {
  interface DotNetNamespace {
    invokeMethodAsync<T>(
      assemblyName: string,
      methodIdentifier: string,
      ...args: unknown[]
    ): Promise<T>;

    createJSObjectReference(jsObject: unknown): JsObjectReference;

    disposeJSObjectReference?(jsObjectReference: JsObjectReference): void;
  }

  interface DotNetStreamReference {
    arrayBuffer(): Promise<ArrayBuffer>;
    stream?(): Promise<ReadableStream<Uint8Array>>;
  }

  interface DotNetObjectReference<T> {
    invokeMethodAsync(methodName: keyof T, ...args: unknown[]): Promise<unknown>;
  }

  interface JsObjectReference {
    __jsObjectId: number;
  }
}
