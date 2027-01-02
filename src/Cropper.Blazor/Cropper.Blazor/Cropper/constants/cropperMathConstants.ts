export const DEFAULT_INITIAL_COVERAGE = 0.5;
export const NO_INITIAL_COVERAGE = 0;
export const DEFAULT_SCALE_STEP = 0.1;
export const DEFAULT_GRID_ROWS = 3;
export const DEFAULT_GRID_COLUMNS = 3;
export const DEGREES_IN_HALF_CIRCLE = 180;
export const DEGREE_UNIT = "deg";
export const ZOOM_RATIO_EPSILON = 0.0001;
export const RESIZE_EPSILON_PX = 0.5;
export const SELECTION_LIMIT_EPSILON = 0.05;
export const MIN_POSITIVE_RATIO = 0.0001;
export const ANCHOR_EDGE_TOLERANCE_PX = 1.5;
export const CENTER_DIVISOR = 2;
export const FULL_CIRCLE_RADIANS = Math.PI * CENTER_DIVISOR;
export const IDENTITY_SCALE = 1;
export const MIN_PIXEL_DIMENSION = 1;
export const DEFAULT_ROTATION_ANGLE = 0;
export const RADIAN_START = 0;
export const CANVAS_ORIGIN = 0;
export const PERCENTAGE_DIVISOR = 100;
export const MIN_POLYGON_COORDINATES = 6;
export const COORDINATE_PAIR_STRIDE = 2;

export const MATRIX_2D_INDEX = {
  SCALE_X: 0,
  SKEW_Y: 1,
  SKEW_X: 2,
  SCALE_Y: 3,
  TRANSLATE_X: 4,
  TRANSLATE_Y: 5,
} as const;
