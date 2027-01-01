import {
  ACTION_MOVE,
  ACTION_NONE,
  ACTION_RESIZE_EAST,
  ACTION_RESIZE_NORTH,
  ACTION_RESIZE_NORTHEAST,
  ACTION_RESIZE_NORTHWEST,
  ACTION_RESIZE_SOUTH,
  ACTION_RESIZE_SOUTHEAST,
  ACTION_RESIZE_SOUTHWEST,
  ACTION_RESIZE_WEST,
  ACTION_ROTATE,
  ACTION_SCALE,
  ACTION_SELECT,
  ACTION_TRANSFORM,
  ATTRIBUTE_ACTION,
  CROPPER_CANVAS,
  CROPPER_CROSSHAIR,
  CROPPER_GIRD,
  CROPPER_HANDLE,
  CROPPER_IMAGE,
  CROPPER_SELECTION,
  CROPPER_SHADE,
  CROPPER_VIEWER,
  OBJECT_FIT_CONTAIN,
} from "cropperjs";

export const CSS_PIXEL_UNIT = "px";
export const CSS_ID_PREFIX = "#";
export const BOOLEAN_FALSE_VALUE = "false";
export const CROPPER_INSET_AUTO = "auto";

export const DOM_PROPERTY_NAMES = {
  POINTER_EVENT: "PointerEvent",
  TARGET: "target",
} as const;

export const CROPPER_ELEMENT_TAGS = {
  CANVAS: CROPPER_CANVAS,
  IMAGE: CROPPER_IMAGE,
  SHADE: CROPPER_SHADE,
  HANDLE: CROPPER_HANDLE,
  SELECTION: CROPPER_SELECTION,
  GRID: CROPPER_GIRD,
  CROSSHAIR: CROPPER_CROSSHAIR,
  VIEWER: CROPPER_VIEWER,
} as const;

export const CROPPER_SELECTORS = {
  SHADE: CROPPER_SHADE,
  CANVAS_DIRECT_HANDLE: `:scope > ${CROPPER_HANDLE}`,
  PLAIN_HANDLE: `${CROPPER_HANDLE}[plain]`,
  GRID: CROPPER_GIRD,
  CROSSHAIR: CROPPER_CROSSHAIR,
  SELECTION_MOVE_HANDLE: `:scope > ${CROPPER_HANDLE}:not([${ATTRIBUTE_ACTION}$='-resize'])`,
  RESIZE_HANDLES: `${CROPPER_HANDLE}[${ATTRIBUTE_ACTION}$='-resize']`,
} as const;

export const CROPPER_ATTRIBUTES = {
  ID: "id",
  SRC: "src",
  ACTION: ATTRIBUTE_ACTION,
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
  ACTION_NONE,
  ACTION_SELECT,
  ACTION_MOVE,
  ACTION_SCALE,
  ACTION_ROTATE,
  ACTION_TRANSFORM,
  ACTION_RESIZE_NORTH,
  ACTION_RESIZE_EAST,
  ACTION_RESIZE_SOUTH,
  ACTION_RESIZE_WEST,
  ACTION_RESIZE_NORTHEAST,
  ACTION_RESIZE_NORTHWEST,
  ACTION_RESIZE_SOUTHEAST,
  ACTION_RESIZE_SOUTHWEST,
]);

export const CROPPER_DEFAULTS = {
  LEGACY_CROP_ACTION: "crop",
  DEFAULT_SELECTION_SHAPE: "default",
  IMAGE_INITIAL_FIT: OBJECT_FIT_CONTAIN,
  CANVAS_THEME_COLOR: "#39f",
  HANDLE_THEME_COLOR: "rgba(51, 153, 255, 0.5)",
  MOVE_HANDLE_THEME_COLOR: "rgba(255, 255, 255, 0.35)",
  SELECTION_ID_PREFIX: `${CROPPER_SELECTION}-`,
  GRID_ROLE: "grid",
  RESIZE_HANDLE_SUFFIX: "-resize",
} as const;

export const RESIZE_HANDLE_DIRECTIONS = ["n", "e", "s", "w", "ne", "nw", "se", "sw"] as const;

export const SELECTION_RESIZE_DIRECTION_SETS = {
  WEST: new Set([
    ACTION_RESIZE_WEST,
    ACTION_RESIZE_NORTHWEST,
    ACTION_RESIZE_SOUTHWEST,
  ]) as ReadonlySet<string>,
  EAST: new Set([
    ACTION_RESIZE_EAST,
    ACTION_RESIZE_NORTHEAST,
    ACTION_RESIZE_SOUTHEAST,
  ]) as ReadonlySet<string>,
  NORTH: new Set([
    ACTION_RESIZE_NORTH,
    ACTION_RESIZE_NORTHWEST,
    ACTION_RESIZE_NORTHEAST,
  ]) as ReadonlySet<string>,
  SOUTH: new Set([
    ACTION_RESIZE_SOUTH,
    ACTION_RESIZE_SOUTHWEST,
    ACTION_RESIZE_SOUTHEAST,
  ]) as ReadonlySet<string>,
  VERTICAL_ONLY: new Set([ACTION_RESIZE_NORTH, ACTION_RESIZE_SOUTH]) as ReadonlySet<string>,
} as const;

export const SELECTION_LIMIT_KEYS = [
  "minWidth",
  "maxWidth",
  "minHeight",
  "maxHeight",
  "minAspectRatio",
  "maxAspectRatio",
] as const;
