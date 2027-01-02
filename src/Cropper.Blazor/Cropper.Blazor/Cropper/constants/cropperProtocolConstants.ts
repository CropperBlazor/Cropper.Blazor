export const BLOB_URL_PREFIX = "blob:";

export const SIGNALR_BASE64_ENVELOPE_RESERVE_BYTES = 256;
export const SIGNALR_ENVELOPE_DIVISOR = 8;
export const BASE64_GROUP_CHARS = 4;
export const BASE64_GROUP_BYTES = 3;
export const MIN_SMART_CHUNK_BYTES = 1;
export const BACKGROUND_TASK_DELAY_MS = 0;
export const DEFAULT_FILE_INDEX = 0;

export const JS_TYPES = {
  UNDEFINED: "undefined",
  FUNCTION: "function",
  NUMBER: "number",
  STRING: "string",
  OBJECT: "object",
} as const;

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
