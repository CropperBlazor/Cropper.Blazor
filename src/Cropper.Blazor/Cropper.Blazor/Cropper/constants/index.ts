import * as DomConstants from "./cropperDomConstants";
import * as EventConstants from "./cropperEventConstants";
import * as MathConstants from "./cropperMathConstants";
import * as ProtocolConstants from "./cropperProtocolConstants";

export * from "./cropperDomConstants";
export * from "./cropperEventConstants";
export * from "./cropperMathConstants";
export * from "./cropperProtocolConstants";

export const CROPPER_CONSTANTS = Object.freeze({
  DOM: DomConstants,
  EVENTS: EventConstants,
  MATH: MathConstants,
  PROTOCOL: ProtocolConstants,
});
