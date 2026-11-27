export namespace CropperBlazor.Components {
  export interface ImageUrlReceiver {
    ReceiveImageUrl(objectUrl: string): Promise<void>;
    ReceiveImageUrlError(errorMessage: string): Promise<void>;
  }
}
