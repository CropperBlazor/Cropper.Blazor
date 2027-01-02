import {
  EVENT_ACTION,
  EVENT_ACTION_END,
  EVENT_ACTION_MOVE,
  EVENT_ACTION_START,
  EVENT_CHANGE,
  EVENT_TRANSFORM,
  EVENT_WHEEL,
} from "cropperjs";

export const EVENT_PHASE_NONE = 0;

export const CROPPER_DOM_EVENTS = {
  ACTION: EVENT_ACTION,
  ACTION_START: EVENT_ACTION_START,
  ACTION_MOVE: EVENT_ACTION_MOVE,
  ACTION_END: EVENT_ACTION_END,
  CHANGE: EVENT_CHANGE,
  TRANSFORM: EVENT_TRANSFORM,
  WHEEL: EVENT_WHEEL,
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
