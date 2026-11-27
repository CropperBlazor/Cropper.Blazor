import type { CropperBlazor as ImageUrlReceiverTypes } from "../types/components/image-url-receiver.custom";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";

export namespace CropperBlazor.Helpers {
  export class CropperUrlImageHelper {
    async getImageUsingStreaming(
      imageStream: DotNetTypes.Global.DotNetStreamReference,
    ): Promise<string> {
      const buf: ArrayBuffer = await imageStream.arrayBuffer();
      const blob: Blob = new Blob([buf]);

      return URL.createObjectURL(blob);
    }

    getImageUsingStreamingInBackground(
      imageStream: DotNetTypes.Global.DotNetStreamReference,
      dotNetImageUrlReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageUrlReceiverTypes.Components.ImageUrlReceiver>,
    ): void {
      setTimeout(async () => {
        try {
          const objectUrl: string = await this.getImageUsingStreaming(imageStream);

          await dotNetImageUrlReceiverRef.invokeMethodAsync("ReceiveImageUrl", objectUrl);
        } catch (error) {
          const message = error instanceof Error ? error.message : String(error);

          await dotNetImageUrlReceiverRef.invokeMethodAsync("ReceiveImageUrlError", message);
        }
      }, 0);
    }

    revokeObjectUrl(url: string) {
      URL.revokeObjectURL(url);
    }
  }
}
