import Cropper from 'cropperjs';
import { CropperImage, CropperOptions, CropperSelection } from 'cropperjs';
declare global {
	interface Window {
		cropper: CropperDecorator;
		cropperUrlImageHelper: CropperBlazor$8.Helpers.CropperUrlImageHelper;
	}
}
declare namespace CropperBlazor$1.Components {
	
	export interface CroppedCanvasReceiver {
		
		ReceiveCanvasReference(canvasRef: HTMLCanvasElement): void | Promise<void>;
		
		HandleCanvasProcessingError(errorMessage: string): void | Promise<void>;
	}
}
declare namespace CropperBlazor$2.Components {
	
	export interface ImageReceiver {
		
		HandleImageProcessingError(errorMessage: string): void;
		
		ReceiveImageChunk(chunk: Uint8Array): Promise<boolean | void>;
		
		CompleteImageTransfer(): void;
		
		CompleteImageTransferWithChunk?(chunk: Uint8Array): Promise<boolean | void>;
	}
}
declare namespace CropperBlazor$3.Data {
	type OriginalEventDataJS = {
		button?: number;
		buttons?: number;
		clientX?: number;
		clientY?: number;
		deltaX?: number;
		deltaY?: number;
		pageX?: number;
		pageY?: number;
		pointerType?: string;
		shiftKey?: boolean;
		type: string;
	};
	type CropEventDataJS = {
		action: string;
		originalEvent: OriginalEventDataJS | null;
	};
}
declare namespace CropperBlazor$4.Data {
	type ZoomEventDataJS = {
		oldRatio: number;
		ratio: number;
		originalEvent: CropperBlazor$3.Data.OriginalEventDataJS | null;
	};
}
declare namespace CropperBlazor$5.Data {
	type CropperEventDataJS = CropperBlazor$3.Data.CropEventDataJS | CropperBlazor$4.Data.ZoomEventDataJS;
	type CropperJSEventData = {
		isTrusted: boolean;
		detail: CropperEventDataJS;
		type: string;
		eventPhase: number;
		bubbles: boolean;
		cancelable: boolean;
		defaultPrevented: boolean;
		composed: boolean;
		timeStamp: number;
		returnValue: boolean;
		cancelBubble: boolean;
		correlationId?: string;
	};
}
declare namespace CropperBlazor$6.Data {
	type CropperAction = "none" | "select" | "move" | "scale" | "rotate" | "transform" | "n-resize" | "e-resize" | "s-resize" | "w-resize" | "ne-resize" | "nw-resize" | "se-resize" | "sw-resize";
	type CropperImageFit = "contain" | "cover" | "fill" | "none" | "scale-down";
	type CanvasElementOptions = {
		background?: boolean | null;
		disabled?: boolean | null;
		hidden?: boolean | null;
		scaleStep?: number | null;
		slottable?: boolean | null;
		themeColor?: string | null;
	};
	type ImageElementOptions = {
		alt?: string | null;
		hidden?: boolean | null;
		initialFit?: CropperImageFit | null;
		maxFit?: CropperImageFit | null;
		maxInset?: string | null;
		minFit?: CropperImageFit | null;
		minInset?: string | null;
		rotatable?: boolean | null;
		scalable?: boolean | null;
		skewable?: boolean | null;
		slottable?: boolean | null;
		translatable?: boolean | null;
		zoomAroundCenter?: boolean | null;
	};
	type ShadeElementOptions = {
		borderRadius?: string | null;
		height?: number | null;
		hidden?: boolean | null;
		slottable?: boolean | null;
		themeColor?: string | null;
		width?: number | null;
		x?: number | null;
		y?: number | null;
	};
	type HandleElementOptions = {
		action?: CropperAction | null;
		hidden?: boolean | null;
		plain?: boolean | null;
		slottable?: boolean | null;
		themeColor?: string | null;
	};
	type SelectionElementOptions = {
		aspectRatio?: number | null;
		borderRadius?: string | null;
		dynamic?: boolean | null;
		height?: number | null;
		hidden?: boolean | null;
		initialAspectRatio?: number | null;
		initialCoverage?: number | null;
		keyboard?: boolean | null;
		linked?: boolean | null;
		maxInset?: string | null;
		minInset?: string | null;
		movable?: boolean | null;
		multiple?: boolean | null;
		outlined?: boolean | null;
		precise?: boolean | null;
		resizable?: boolean | null;
		resizeAroundCenter?: boolean | null;
		slottable?: boolean | null;
		width?: number | null;
		x?: number | null;
		y?: number | null;
		zoomable?: boolean | null;
		zoomAroundCenter?: boolean | null;
	};
	type GridElementOptions = {
		bordered?: boolean | null;
		columns?: number | null;
		covered?: boolean | null;
		hidden?: boolean | null;
		rows?: number | null;
		slottable?: boolean | null;
		themeColor?: string | null;
	};
	type CrosshairElementOptions = {
		centered?: boolean | null;
		hidden?: boolean | null;
		slottable?: boolean | null;
		themeColor?: string | null;
	};
	type ResizeHandleElementOptions = {
		hidden?: boolean | null;
		slottable?: boolean | null;
		themeColor?: string | null;
	};
	export type CropperExtendedOptions = CropperOptions & {
		correlationId?: string;
		aspectRatio?: number | null;
		autoCrop?: boolean | null;
		autoCropArea?: number | null;
		background?: boolean | null;
		canvasOptions?: CanvasElementOptions | null;
		canvasHidden?: boolean | null;
		canvasThemeColor?: string | null;
		center?: boolean | null;
		cropBoxMovable?: boolean | null;
		cropBoxResizable?: boolean | null;
		crosshairCentered?: boolean | null;
		crosshairOptions?: CrosshairElementOptions | null;
		crosshairHidden?: boolean | null;
		crosshairThemeColor?: string | null;
		dragMode?: "crop" | "move" | "none" | null;
		disabled?: boolean | null;
		gridBordered?: boolean | null;
		gridColumns?: number | null;
		gridCovered?: boolean | null;
		gridHidden?: boolean | null;
		gridOptions?: GridElementOptions | null;
		gridRows?: number | null;
		gridThemeColor?: string | null;
		handleAction?: CropperAction | null;
		handleHidden?: boolean | null;
		handleOptions?: HandleElementOptions | null;
		handlePlain?: boolean | null;
		handleThemeColor?: string | null;
		guides?: boolean | null;
		highlight?: boolean | null;
		imageAlt?: string | null;
		imageHidden?: boolean | null;
		imageInitialFit?: CropperImageFit | null;
		imageMaxFit?: CropperImageFit | null;
		imageMaxInset?: string | null;
		imageMinFit?: CropperImageFit | null;
		imageMinInset?: string | null;
		imageOptions?: ImageElementOptions | null;
		imageZoomAroundCenter?: boolean | null;
		initialAspectRatio?: number | null;
		minCanvasHeight?: number | null;
		minCanvasWidth?: number | null;
		minCropBoxHeight?: number | null;
		minCropBoxWidth?: number | null;
		modal?: boolean | null;
		movable?: boolean | null;
		moveHandleAction?: CropperAction | null;
		moveHandleHidden?: boolean | null;
		moveHandleOptions?: HandleElementOptions | null;
		moveHandleThemeColor?: string | null;
		rotatable?: boolean | null;
		scalable?: boolean | null;
		selectionBorderRadius?: string | null;
		selectionDynamic?: boolean | null;
		selectionHidden?: boolean | null;
		selectionLinked?: boolean | null;
		selectionMaxInset?: string | null;
		selectionMaximumCount?: number | null;
		selectionMinInset?: string | null;
		selectionMultiple?: boolean | null;
		selectionOptions?: SelectionElementOptions | null;
		selectionPrecise?: boolean | null;
		selectionResizeAroundCenter?: boolean | null;
		selectionZoomAroundCenter?: boolean | null;
		shadeBorderRadius?: string | null;
		shadeHidden?: boolean | null;
		shadeOptions?: ShadeElementOptions | null;
		shadeThemeColor?: string | null;
		skewable?: boolean | null;
		keyboard?: boolean | null;
		outlined?: boolean | null;
		preview?: string | Element | Element[] | NodeListOf<Element> | null;
		resizeHandleHidden?: boolean | null;
		resizeHandleOptions?: ResizeHandleElementOptions | null;
		resizeHandleThemeColor?: string | null;
		zoomOnTouch?: boolean | null;
		zoomOnWheel?: boolean | null;
		zoomable?: boolean | null;
		setDataOptions?: {
			x?: number | null;
			y?: number | null;
			width?: number | null;
			height?: number | null;
			rotate?: number | null;
			scaleX?: number | null;
			scaleY?: number | null;
		} | null;
		wheelZoomRatio?: number | null;
	};
	export {};
}
declare namespace CropperBlazor$7.Global {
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
declare namespace CropperBlazor$8.Helpers {
	class CropperUrlImageHelper {
		getImageUsingStreaming(imageStream: CropperBlazor$7.Global.DotNetStreamReference): Promise<string>;
		getObjectUrlFromInputElement(inputElement: HTMLInputElement | null, fileIndex?: number): string;
		sendTextToImageReceiver(text: string, dotNetImageReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$2.Components.ImageReceiver>, maximumReceiveChunkSize?: number): Promise<boolean>;
		getImageUsingStreamingInBackground(imageStream: CropperBlazor$7.Global.DotNetStreamReference, dotNetImageReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$2.Components.ImageReceiver>, maximumReceiveChunkSize?: number): void;
		getImageFromInputElementInBackground(inputElement: HTMLInputElement | null, dotNetImageReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$2.Components.ImageReceiver>, fileIndex?: number, maximumReceiveChunkSize?: number): void;
		revokeObjectUrl(url: string | null | undefined): void;
		revokeObjectUrlFromElement(element: Element | null | undefined): void;
	}
}
declare namespace CropperBlazor.Components {
	
	export interface ICropperComponentBase {
		
		IsReady(eventData: unknown): void;
		
		CropperIsStarted(eventData: unknown): void;
		
		CropperIsMoved(eventData: unknown): void;
		
		CropperIsEnded(eventData: unknown): void;
		
		CropperIsCroped(eventData: unknown): void;
		
		CropperIsZoomed(eventData: unknown): void;
	}
}
export declare class CropperDecorator {
	private readonly state;
	private readonly eventDispatcher;
	private readonly canvasCommands;
	private readonly imageCommands;
	private readonly selectionCommands;
	private readonly dataCommands;
	private readonly viewerCommands;
	private readonly backgroundExports;
	clear(id: CropperId): void;
	crop(id: CropperId): void;
	destroy(id: CropperId): void;
	disable(id: CropperId): void;
	enable(id: CropperId): void;
	getCanvasData(id: CropperId): {
		left: number;
		top: number;
		width: number;
		height: number;
		naturalWidth: number;
		naturalHeight: number;
	};
	getContainerData(id: CropperId): {
		width: number;
		height: number;
	};
	getCropBoxData(id: CropperId): {
		left: number;
		top: number;
		width: number;
		height: number;
	};
	getCroppedCanvasInBackground(id: CropperId, options: LegacyCroppedCanvasOptions, dotNetCanvasReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$1.Components.CroppedCanvasReceiver>): Promise<void>;
	getData(id: CropperId, rounded?: boolean): {
		x: number;
		y: number;
		width: number;
		height: number;
		rotate: number;
		scaleX: number;
		scaleY: number;
	};
	getImageData(id: CropperId): {
		left: number;
		top: number;
		width: number;
		height: number;
		rotate: number;
		scaleX: number;
		scaleY: number;
		naturalWidth: number;
		naturalHeight: number;
		aspectRatio: number;
	};
	move(id: CropperId, offsetX: number, offsetY?: number): CropperImage;
	moveTo(id: CropperId, x: number, y?: number): CropperImage;
	center(id: CropperId, size: string): CropperImage;
	replace(id: CropperId, url: string, revokePreviousBlobUrl?: boolean): void;
	reset(id: CropperId): void;
	resetSelection(id: CropperId): CropperSelection;
	centerSelection(id: CropperId): CropperSelection;
	clearSelection(id: CropperId): void;
	moveSelectionTo(id: CropperId, x: number, y: number): CropperSelection;
	changeSelection(id: CropperId, x: number, y: number, width: number, height: number, aspectRatio?: NullableNumber): CropperSelection;
	changeSelectionByIndex(id: CropperId, index: number, x: number, y: number, width: number, height: number, aspectRatio?: NullableNumber): CropperSelection | undefined;
	createSelection(id: CropperId, x: number, y: number, width: number, height: number): void;
	removeSelectionByIndex(id: CropperId, index: number): void;
	setSelectionShapeByIndex(id: CropperId, index: number, shape: CropperSelectionShape): void;
	replaceImageInBackground(id: CropperId, imageStream: CropperBlazor$7.Global.DotNetStreamReference, dotNetImageReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$2.Components.ImageReceiver>, maximumReceiveChunkSize?: number, revokePreviousBlobUrl?: boolean): void;
	replaceImageFromInputElementInBackground(id: CropperId, inputElement: HTMLInputElement | null, dotNetImageReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$2.Components.ImageReceiver>, fileIndex?: number, maximumReceiveChunkSize?: number, revokePreviousBlobUrl?: boolean): void;
	getSelectionCount(id: CropperId): number;
	getSelectionsData(id: CropperId): CropperSelectionData[];
	getSelectionCanvasInBackground(id: CropperId, options: LegacyCroppedCanvasOptions, dotNetCanvasReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$1.Components.CroppedCanvasReceiver>): Promise<void>;
	getSelectionCanvasByIndexInBackground(id: CropperId, index: number, options: LegacyCroppedCanvasOptions, dotNetCanvasReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$1.Components.CroppedCanvasReceiver>): Promise<void>;
	initializeViewer(id: CropperId, viewerElement: HTMLElement | null, selectionIndexOrViewerElementId?: number | string, viewerElementId?: string): void;
	rotate(id: CropperId, degree: number): CropperImage;
	rotateTo(id: CropperId, degree: number): CropperImage;
	scale(id: CropperId, x: number, y?: number): CropperImage;
	scaleX(id: CropperId, x: number): CropperImage;
	scaleY(id: CropperId, y: number): CropperImage;
	setAspectRatio(id: CropperId, ratio: number): void;
	setCanvasData(id: CropperId, data: LegacyCanvasData): CropperImage;
	setCropBoxData(id: CropperId, data: LegacyCropBoxData): CropperSelection;
	setData(id: CropperId, data: LegacyCropperData): void;
	setDragMode(id: CropperId, mode: string): void;
	zoom(id: CropperId, ratio: number): CropperImage;
	zoomTo(id: CropperId, ratio: number, pivotX: number, pivotY: number): CropperImage;
	setZoomLimits(id: CropperId, minRatio?: NullableNumber, maxRatio?: NullableNumber): void;
	setSelectionShape(id: CropperId, shape: CropperSelectionShape): void;
	get cropperInstances(): Record<string, Cropper>;
	private clampZoomRatio;
	private dispatchZoomEvent;
	private getImageZoomRatio;
	getJSEventData(instance: Event | CustomEvent, correlationId: string | undefined, detail?: CropperBlazor$5.Data.CropperEventDataJS): CropperBlazor$5.Data.CropperJSEventData;
	getJSEventDataDetail(instance: Event | CustomEvent): CropperBlazor$5.Data.CropperEventDataJS;
	onReady(imageObject: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor.Components.ICropperComponentBase>, id: string | undefined): void;
	onCropStart(imageObject: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor.Components.ICropperComponentBase>, e: Event, id: string | undefined): void;
	onCropMove(imageObject: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor.Components.ICropperComponentBase>, e: Event, id: string | undefined): void;
	onCropEnd(imageObject: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor.Components.ICropperComponentBase>, e: Event, id: string | undefined): void;
	onCrop(imageObject: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor.Components.ICropperComponentBase>, e: Event, id: string | undefined): void;
	onZoom(imageObject: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor.Components.ICropperComponentBase>, e: Event, id: string | undefined): void;
	initCropper(id: CropperId, image: HTMLImageElement | HTMLCanvasElement, optionsImage: CropperBlazor$6.Data.CropperExtendedOptions, imageObject?: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor.Components.ICropperComponentBase>): void;
	readBlobInChunks(blob: Blob | null, dotNetImageReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$2.Components.ImageReceiver>, maximumReceiveChunkSize?: number): Promise<void>;
	sendCanvasInChunks(canvas: HTMLCanvasElement, dotNetImageReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$2.Components.ImageReceiver>, type?: string, encoderOptions?: number, maximumReceiveChunkSize?: number): void;
	sendImageInChunks(cropperComponentId: CropperId, options: LegacyCroppedCanvasOptions, dotNetImageReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$2.Components.ImageReceiver>, type?: string, encoderOptions?: number, maximumReceiveChunkSize?: number): void;
	sendCanvasObjectUrlInBackground(canvas: HTMLCanvasElement, dotNetImageReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$2.Components.ImageReceiver>, type?: string, encoderOptions?: number, maximumReceiveChunkSize?: number): void;
	sendCroppedCanvasObjectUrlInBackground(cropperComponentId: CropperId, options: LegacyCroppedCanvasOptions, dotNetImageReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$2.Components.ImageReceiver>, type?: string, encoderOptions?: number, maximumReceiveChunkSize?: number): void;
	sendSelectionCanvasObjectUrlInBackground(cropperComponentId: CropperId, options: LegacyCroppedCanvasOptions, dotNetImageReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$2.Components.ImageReceiver>, type?: string, encoderOptions?: number, maximumReceiveChunkSize?: number): void;
	sendSelectionCanvasObjectUrlByIndexInBackground(cropperComponentId: CropperId, index: number, options: LegacyCroppedCanvasOptions, dotNetImageReceiverRef: CropperBlazor$7.Global.DotNetObjectReference<CropperBlazor$2.Components.ImageReceiver>, type?: string, encoderOptions?: number, maximumReceiveChunkSize?: number): void;
	private getCropperParts;
	private tryGetCropperParts;
	private getActiveSelection;
	private getSelections;
	private getSelectionFromEvent;
	private applyOptions;
	private getElementOffset;
	private registerEvents;
	private preventSelectionAboveMaximum;
	private keepSelectionsVisibleOnCanvasSelect;
	private replaceSelectionOnCanvasSelect;
	private ensureSelectionActionCoordinates;
	private ensureActionRelatedEvent;
	private ensureCanvasSelectAction;
	private isCanvasSelectAction;
	private preventLimitedNativeZoom;
	private getSyntheticMouseEvent;
	private ensureMouseEventTarget;
	private unregisterEvents;
	private getPreviewElements;
	private getLimitedSelection;
	private ensureVisibleSelection;
}
export type CropperId = string;
export type CropperSelectionData = {
	index: number;
	active: boolean;
	x: number;
	y: number;
	width: number;
	height: number;
	aspectRatio?: NullableNumber;
	shape?: string | null;
};
export type CropperSelectionShape = "default" | "close" | "pentagon" | "circle" | "arrow";
export type LegacyCanvasData = {
	left?: NullableNumber;
	top?: NullableNumber;
	width?: NullableNumber;
	height?: NullableNumber;
};
export type LegacyCropBoxData = LegacyCanvasData;
export type LegacyCroppedCanvasOptions = {
	width?: NullableNumber;
	height?: NullableNumber;
	minWidth?: NullableNumber;
	minHeight?: NullableNumber;
	maxWidth?: NullableNumber;
	maxHeight?: NullableNumber;
	fillColor?: string | null;
	imageSmoothingEnabled?: boolean | null;
	imageSmoothingQuality?: ImageSmoothingQuality | null;
	rounded?: boolean | null;
};
export type LegacyCropperData = {
	x?: NullableNumber;
	y?: NullableNumber;
	width?: NullableNumber;
	height?: NullableNumber;
	rotate?: NullableNumber;
	scaleX?: NullableNumber;
	scaleY?: NullableNumber;
};
export type NullableNumber = number | null | undefined;
