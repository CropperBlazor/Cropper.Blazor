import type Cropper from "cropperjs";
import type { CropperCanvas, CropperImage, CropperSelection, CropperViewer } from "cropperjs";
import type { CropperBlazor as DataOptionsTypes } from "./types/data/cropper-extended-options";

export type CropperId = string;

export type CropperEventHandlerRegistration = {
  element: EventTarget;
  type: string;
  listener: EventListener;
  capture?: boolean;
};

export type NullableNumber = number | null | undefined;

export type LegacyCropperData = {
  x?: NullableNumber;
  y?: NullableNumber;
  width?: NullableNumber;
  height?: NullableNumber;
  rotate?: NullableNumber;
  scaleX?: NullableNumber;
  scaleY?: NullableNumber;
};

export type LegacyCanvasData = {
  left?: NullableNumber;
  top?: NullableNumber;
  width?: NullableNumber;
  height?: NullableNumber;
};

export type LegacyCropBoxData = LegacyCanvasData;

export type LegacySelectionData = LegacyCropBoxData & {
  x?: NullableNumber;
  y?: NullableNumber;
};

export type CroppedCanvasExportOptions = {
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
  polygon?: readonly number[] | null;
};

export type CropperInstanceParts = {
  instance: Cropper;
  canvas: CropperCanvas;
  image: CropperImage;
  selection: CropperSelection;
};

export type CropperWithSelections = Cropper & {
  getCropperSelections?: () => NodeListOf<CropperSelection>;
};

export type CropperSelectionActionDetail = {
  action?: string;
  endX?: NullableNumber;
  endY?: NullableNumber;
  relatedEvent?: Event | null;
  startX?: NullableNumber;
  startY?: NullableNumber;
};

export type SanitizedOriginalEvent = {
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

export type CropperSelectionShape = "default" | "close" | "pentagon" | "circle" | "arrow";

export type CropperSelectionData = {
  index: number;
  active: boolean;
  zoomable: boolean;
  x: number;
  y: number;
  width: number;
  height: number;
  aspectRatio?: NullableNumber;
  shape?: string | null;
};

export type LegacyCropperInstanceOptions = {
  activeEvents?: DataOptionsTypes.Data.CropperActiveEvents | null;
  globalAspectRatio?: NullableNumber;
  globalSelectionBorderRadius?: string | null;
  globalZoomable?: boolean;
  restrictSelectionToImage?: boolean;
  selectionMaximumCount?: NullableNumber;
  zoomOnTouch: boolean;
  zoomOnWheel: boolean;
};

export type ZoomLimits = {
  minRatio?: NullableNumber;
  maxRatio?: NullableNumber;
};

export type ZoomEventRatio = {
  oldRatio: number;
  ratio: number;
};

export type SelectionLimits = {
  minWidth?: NullableNumber;
  maxWidth?: NullableNumber;
  minHeight?: NullableNumber;
  maxHeight?: NullableNumber;
  minAspectRatio?: NullableNumber;
  maxAspectRatio?: NullableNumber;
};

export type SelectionBounds = {
  minX?: number;
  minY?: number;
  maxWidth?: number;
  maxHeight?: number;
};

export type SelectionRect = {
  x: number;
  y: number;
  width: number;
  height: number;
};

export type SelectionResizeAnchor = {
  selection: CropperSelection;
  action: string;
  left: number;
  top: number;
  right: number;
  bottom: number;
  centerX: number;
  centerY: number;
  bounds?: SelectionBounds;
};

export type CropperRuntimeState = {
  instances: Map<CropperId, Cropper>;
  eventHandlers: Map<CropperId, CropperEventHandlerRegistration[]>;
  instanceOptions: Map<CropperId, LegacyCropperInstanceOptions>;
  resizeCleanups: Map<CropperId, () => void>;
  viewers: WeakMap<HTMLElement, CropperViewer>;
  zoomLimits: Map<CropperId, ZoomLimits>;
  zoomEventRatios: Map<CropperId, ZoomEventRatio>;
  selectionLimits: Map<CropperId, SelectionLimits>;
  selectionIndexLimits: Map<CropperId, Map<number, SelectionLimits>>;
};

export type CropperViewerOptions = {
  resize?: string | null;
  slottable?: boolean | null;
  themeColor?: string | null;
  hidden?: boolean | null;
  shadowRootMode?: string | null;
};

export type LimitedSelection = {
  x: number;
  y: number;
  width: number;
  height: number;
  changed: boolean;
};
