declare namespace CropperBlazor$1.Global {
	interface DotNetNamespace {
		invokeMethodAsync<T>(assemblyName: string, methodIdentifier: string, ...args: any[]): Promise<T>;
		createJSObjectReference(jsObject: any): JsObjectReference;
	}
	interface DotNetStreamReference {
		arrayBuffer(): Promise<ArrayBuffer>;
		stream?(): Promise<ReadableStream<Uint8Array>>;
	}
	interface DotNetObjectReference<T> {
		invokeMethodAsync(methodName: keyof T, ...args: any[]): Promise<any>;
	}
	interface JsObjectReference {
		__jsObjectId: number;
	}
}
declare namespace CropperBlazor$2.Helpers {
	class CropperUrlImageHelper {
		getImageUsingStreaming(imageStream: CropperBlazor$1.Global.DotNetStreamReference): Promise<string>;
		getObjectUrlFromInputElement(inputElement: HTMLInputElement | null, fileIndex?: number): string;
		sendTextToImageReceiver(text: string, dotNetImageReceiverRef: CropperBlazor$1.Global.DotNetObjectReference<CropperBlazor.Components.ImageReceiver>, maximumReceiveChunkSize?: number): Promise<void>;
		getImageUsingStreamingInBackground(imageStream: CropperBlazor$1.Global.DotNetStreamReference, dotNetImageReceiverRef: CropperBlazor$1.Global.DotNetObjectReference<CropperBlazor.Components.ImageReceiver>, maximumReceiveChunkSize?: number): void;
		getImageFromInputElementInBackground(inputElement: HTMLInputElement | null, dotNetImageReceiverRef: CropperBlazor$1.Global.DotNetObjectReference<CropperBlazor.Components.ImageReceiver>, fileIndex?: number, maximumReceiveChunkSize?: number): void;
		revokeObjectUrl(url: string | null | undefined): void;
		revokeObjectUrlFromElement(element: Element | null | undefined): void;
	}
}
declare namespace CropperBlazor.Components {
	
	export interface ImageReceiver {
		
		HandleImageProcessingError(errorMessage: string): void;
		
		ReceiveImageChunk(chunk: Uint8Array): Promise<void>;
		
		CompleteImageTransfer(): void;
	}
}
export {
	CropperBlazor$2 as CropperBlazor,
};
