export const BLOB_URL_PREFIX = "blob:";

export const SIGNALR_BASE64_ENVELOPE_RESERVE_BYTES = 256;
export const SIGNALR_ENVELOPE_DIVISOR = 8;
export const BASE64_GROUP_CHARS = 4;
export const BASE64_GROUP_BYTES = 3;
export const MIN_SMART_CHUNK_BYTES = 1;

export const DEFAULT_INITIAL_COVERAGE = 0.5;
export const NO_INITIAL_COVERAGE = 0;
export const DEFAULT_SCALE_STEP = 0.1;
export const DEFAULT_GRID_ROWS = 3;
export const DEFAULT_GRID_COLUMNS = 3;
export const DEGREES_IN_HALF_CIRCLE = 180;
export const DEGREE_UNIT = "deg";
export const CSS_PIXEL_UNIT = "px";
export const CSS_ID_PREFIX = "#";
export const BOOLEAN_FALSE_VALUE = "false";
export const ZOOM_RATIO_EPSILON = 0.0001;
export const RESIZE_EPSILON_PX = 0.5;
export const BACKGROUND_TASK_DELAY_MS = 0;
export const DEFAULT_FILE_INDEX = 0;
export const CENTER_DIVISOR = 2;
export const FULL_CIRCLE_RADIANS = Math.PI * CENTER_DIVISOR;
export const IDENTITY_SCALE = 1;
export const MIN_PIXEL_DIMENSION = 1;
export const DEFAULT_ROTATION_ANGLE = 0;
export const RADIAN_START = 0;
export const CANVAS_ORIGIN = 0;
export const EVENT_PHASE_NONE = 0;

export const JS_TYPES = {
  UNDEFINED: "undefined",
  FUNCTION: "function",
  NUMBER: "number",
  STRING: "string",
  OBJECT: "object",
} as const;

export const DOM_PROPERTY_NAMES = {
  POINTER_EVENT: "PointerEvent",
  TARGET: "target",
} as const;

export const MATRIX_2D_INDEX = {
  SCALE_X: 0,
  SKEW_Y: 1,
  SKEW_X: 2,
  SCALE_Y: 3,
  TRANSLATE_X: 4,
  TRANSLATE_Y: 5,
} as const;

export const CROPPER_ELEMENT_TAGS = {
  CANVAS: "cropper-canvas",
  IMAGE: "cropper-image",
  SHADE: "cropper-shade",
  HANDLE: "cropper-handle",
  SELECTION: "cropper-selection",
  GRID: "cropper-grid",
  CROSSHAIR: "cropper-crosshair",
} as const;

export const CROPPER_SELECTORS = {
  SHADE: "cropper-shade",
  CANVAS_DIRECT_HANDLE: ":scope > cropper-handle",
  PLAIN_HANDLE: "cropper-handle[plain]",
  GRID: "cropper-grid",
  CROSSHAIR: "cropper-crosshair",
  SELECTION_MOVE_HANDLE: ":scope > cropper-handle:not([action$='-resize'])",
  RESIZE_HANDLES: "cropper-handle[action$='-resize']",
} as const;

export const CROPPER_ATTRIBUTES = {
  ID: "id",
  SRC: "src",
  ACTION: "action",
  ACTIVE: "active",
  SELECTION: "selection",
  DATA_CROPPER_FACE: "data-cropper-face",
  HIDDEN: "hidden",
  BACKGROUND: "background",
  DISABLED: "disabled",
  SCALE_STEP: "scale-step",
  THEME_COLOR: "theme-color",
  SHADOW_ROOT_MODE: "shadow-root-mode",
  SLOTTABLE: "slottable",
  ROTATABLE: "rotatable",
  SCALABLE: "scalable",
  SKEWABLE: "skewable",
  TRANSLATABLE: "translatable",
  INITIAL_FIT: "initial-fit",
  MAX_FIT: "max-fit",
  MIN_FIT: "min-fit",
  MAX_INSET: "max-inset",
  MIN_INSET: "min-inset",
  ZOOM_AROUND_CENTER: "zoom-around-center",
  ALT: "alt",
  CROSSORIGIN: "crossorigin",
  DECODING: "decoding",
  ELEMENT_TIMING: "elementtiming",
  FETCHPRIORITY: "fetchpriority",
  LOADING: "loading",
  REFERRERPOLICY: "referrerpolicy",
  SIZES: "sizes",
  SRCSET: "srcset",
  X: "x",
  Y: "y",
  WIDTH: "width",
  HEIGHT: "height",
  BORDER_RADIUS: "border-radius",
  PLAIN: "plain",
  INITIAL_COVERAGE: "initial-coverage",
  ASPECT_RATIO: "aspect-ratio",
  INITIAL_ASPECT_RATIO: "initial-aspect-ratio",
  DYNAMIC: "dynamic",
  LINKED: "linked",
  MOVABLE: "movable",
  RESIZABLE: "resizable",
  RESIZE: "resize",
  RESIZE_AROUND_CENTER: "resize-around-center",
  ZOOMABLE: "zoomable",
  MULTIPLE: "multiple",
  KEYBOARD: "keyboard",
  OUTLINED: "outlined",
  PRECISE: "precise",
  ROLE: "role",
  ROWS: "rows",
  COLUMNS: "columns",
  BORDERED: "bordered",
  COVERED: "covered",
  CENTERED: "centered",
} as const;

export const CROPPER_VIEWER_RESIZE = {
  HORIZONTAL: "horizontal",
  VERTICAL: "vertical",
  NONE: "none",
} as const;

export const VALID_CROPPER_ACTIONS: ReadonlySet<string> = new Set([
  "none",
  "select",
  "move",
  "scale",
  "rotate",
  "transform",
  "n-resize",
  "e-resize",
  "s-resize",
  "w-resize",
  "ne-resize",
  "nw-resize",
  "se-resize",
  "sw-resize",
]);

export const CROPPER_DOM_EVENTS = {
  ACTION: "action",
  ACTION_START: "actionstart",
  ACTION_MOVE: "actionmove",
  ACTION_END: "actionend",
  CHANGE: "change",
  TRANSFORM: "transform",
  WHEEL: "wheel",
  POINTER_MOVE: "pointermove",
} as const;

export const CROPPER_INPUT_TYPES = {
  TOUCH: "touch",
} as const;

export const CROPPER_LEGACY_EVENTS = {
  READY: "ready",
  CROP: "crop",
  CROP_START: "cropstart",
  CROP_MOVE: "cropmove",
  CROP_END: "cropend",
  ZOOM: "zoom",
} as const;

export const CROPPER_DEFAULTS = {
  LEGACY_CROP_ACTION: "crop",
  DEFAULT_SELECTION_SHAPE: "default",
  IMAGE_INITIAL_FIT: "contain",
  CANVAS_THEME_COLOR: "#39f",
  HANDLE_THEME_COLOR: "rgba(51, 153, 255, 0.5)",
  MOVE_HANDLE_THEME_COLOR: "rgba(255, 255, 255, 0.35)",
  SELECTION_ID_PREFIX: "cropper-selection-",
  GRID_ROLE: "grid",
  RESIZE_HANDLE_SUFFIX: "-resize",
} as const;

export const RESIZE_HANDLE_DIRECTIONS = ["n", "e", "s", "w", "ne", "nw", "se", "sw"] as const;

export const IMAGE_RECEIVER_METHODS = {
  RECEIVE_CHUNK: "ReceiveImageChunk",
  COMPLETE_TRANSFER: "CompleteImageTransfer",
  COMPLETE_TRANSFER_WITH_CHUNK: "CompleteImageTransferWithChunk",
  HANDLE_ERROR: "HandleImageProcessingError",
} as const;

export const CANVAS_RECEIVER_METHODS = {
  RECEIVE_CANVAS: "ReceiveCanvasReference",
  HANDLE_ERROR: "HandleCanvasProcessingError",
} as const;

export const CROPPER_EVENT_METHODS = {
  READY: "IsReady",
  START: "CropperIsStarted",
  MOVE: "CropperIsMoved",
  END: "CropperIsEnded",
  CROP: "CropperIsCropped",
  ZOOM: "CropperIsZoomed",
} as const;

export const CROPPER_ACTIVE_EVENT_KEYS = {
  READY: "ready",
  CROP_START: "cropStart",
  CROP_MOVE: "cropMove",
  CROP_END: "cropEnd",
  CROP: "crop",
  ZOOM: "zoom",
} as const;

export const INTEROP_ERROR_MESSAGES = {
  INVALID_CHUNK_SIZE: "maximumReceiveChunkSize must be greater than 0 bytes when specified.",
  INVALID_BLOB: "blob must be a valid Blob object.",
  INVALID_RECEIVER:
    "dotNetImageReceiverRef must be a valid .NET object reference with an invokeMethodAsync function.",
  INVALID_INPUT_ELEMENT: "A valid file input element with selected files is required.",
  CANVAS_BLOB_FAILED: "Failed to create image Blob from canvas.",
  VIEWER_ELEMENT_NOT_FOUND: "Viewer element was not found.",
  ELEMENT_NOT_FOUND: "Cropper custom element was not found.",
  NULL_IMAGE_PARAMETER: "Parameter 'image' must not be null",
  NULL_OPTIONS_PARAMETER: "Parameter 'optionsImage' must not be null",
  selectionNotFound: (index: number): string => `Selection at index ${index} was not found.`,
  cropperNotFound: (id: string): string => `Cropper instance '${id}' was not found.`,
  fileIndexOutOfRange: (index: number, count: number): string =>
    `File index ${index} is out of range for selected files count ${count}.`,
  fileNotFoundAtIndex: (index: number): string => `No file was found at index ${index}.`,
  unsupportedElementType: (image: unknown): string =>
    `Unsupported element type for Cropper: ${Object.prototype.toString.call(image)}`,
} as const;

export function isBlobUrl(url: string | null | undefined): url is string {
  return (
    typeof url === JS_TYPES.STRING &&
    (url as string).slice(0, BLOB_URL_PREFIX.length).toLowerCase() === BLOB_URL_PREFIX
  );
}

export function scheduleMacrotask(
  task: () => void | Promise<void>,
  delayMs = BACKGROUND_TASK_DELAY_MS,
): ReturnType<typeof setTimeout> {
  return setTimeout(() => {
    void task();
  }, delayMs);
}
