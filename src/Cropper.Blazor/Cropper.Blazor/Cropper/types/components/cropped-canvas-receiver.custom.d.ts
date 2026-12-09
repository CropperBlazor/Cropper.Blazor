export namespace CropperBlazor.Components {
  /** Represents a receiver for a cropped canvas streamed from JS to .NET */
  export interface CroppedCanvasReceiver {
    /** Called when a cropped canvas is received from JS */
    ReceiveCanvasReference(canvasRef: HTMLCanvasElement): void | Promise<void>;

    /** Called when canvas processing fails in JS */
    HandleCanvasProcessingError(errorMessage: string): void | Promise<void>;
  }
}
