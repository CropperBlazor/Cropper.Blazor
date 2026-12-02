declare namespace CropperBlazor$1.Global {
	interface DotNetNamespace {
		invokeMethodAsync<T>(assemblyName: string, methodIdentifier: string, ...args: unknown[]): Promise<T>;
		createJSObjectReference(jsObject: unknown): JsObjectReference;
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
declare namespace CropperBlazor$2.Helpers {
	class CropperUrlImageHelper {
		getImageUsingStreaming(imageStream: CropperBlazor$1.Global.DotNetStreamReference): Promise<string>;
		getObjectUrlFromInputElement(inputElement: HTMLInputElement | null, fileIndex?: number): string;
		sendTextToImageReceiver(text: string, dotNetImageReceiverRef: CropperBlazor$1.Global.DotNetObjectReference<CropperBlazor.Components.ImageReceiver>, maximumReceiveChunkSize?: number): Promise<boolean>;
		getImageUsingStreamingInBackground(imageStream: CropperBlazor$1.Global.DotNetStreamReference, dotNetImageReceiverRef: CropperBlazor$1.Global.DotNetObjectReference<CropperBlazor.Components.ImageReceiver>, maximumReceiveChunkSize?: number): void;
		getImageFromInputElementInBackground(inputElement: HTMLInputElement | null, dotNetImageReceiverRef: CropperBlazor$1.Global.DotNetObjectReference<CropperBlazor.Components.ImageReceiver>, fileIndex?: number, maximumReceiveChunkSize?: number): void;
		revokeObjectUrl(url: string | null | undefined): void;
		revokeObjectUrlFromElement(element: Element | null | undefined): void;
	}
}
declare namespace CropperBlazor.Components {
	
	export interface ImageReceiver {
		
		HandleImageProcessingError(errorMessage: string): void;
		
		ReceiveImageChunk(chunk: Uint8Array): Promise<boolean | void>;
		
		CompleteImageTransfer(): void;
		
		CompleteImageTransferWithChunk?(chunk: Uint8Array): Promise<boolean | void>;
	}
}
export {
	CropperBlazor$2 as CropperBlazor,
};
