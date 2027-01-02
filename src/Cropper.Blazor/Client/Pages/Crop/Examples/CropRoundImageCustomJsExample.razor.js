export function getEllipseImageObjectUrlInBackground(sourceCanvas, dotNetImageReceiverRef, maximumReceiveChunkSize) {
    setTimeout(() => {
        try {
            const newCanvas = document.createElement('canvas');
            const ctxCanvas = newCanvas.getContext('2d');
            if (!ctxCanvas) {
                throw new Error('Failed to acquire 2D canvas rendering context.');
            }

            const widthCanvas = sourceCanvas.width;
            const heightCanvas = sourceCanvas.height;

            newCanvas.width = widthCanvas;
            newCanvas.height = heightCanvas;
            ctxCanvas.imageSmoothingEnabled = true;

            // Draw the source image
            ctxCanvas.drawImage(sourceCanvas, 0, 0, widthCanvas, heightCanvas);

            // Clip to ellipse
            ctxCanvas.globalCompositeOperation = 'destination-in';
            ctxCanvas.beginPath();
            ctxCanvas.ellipse(widthCanvas / 2, heightCanvas / 2, widthCanvas / 2, heightCanvas / 2, 0, 0, 2 * Math.PI, true);
            ctxCanvas.fill();

            // Encode to Blob and deliver only a zero-copy blob: Object URL in 1 round-trip
            newCanvas.toBlob(async (blob) => {
                try {
                    if (!(blob instanceof Blob)) {
                        throw new TypeError('Failed to create image Blob from canvas.');
                    }

                    const objectUrl = URL.createObjectURL(blob);
                    try {
                        const accepted = await window.cropperUrlImageHelper.sendTextToImageReceiver(
                            objectUrl,
                            dotNetImageReceiverRef,
                            maximumReceiveChunkSize);
                        if (!accepted) {
                            URL.revokeObjectURL(objectUrl);
                        }
                    } catch (sendError) {
                        URL.revokeObjectURL(objectUrl);
                        throw sendError;
                    }
                } catch (error) {
                    const message = error instanceof Error ? error.message : String(error);
                    await dotNetImageReceiverRef.invokeMethodAsync('HandleImageProcessingError', message).catch(() => undefined);
                }
            }, 'image/png', 1);
        } catch (error) {
            const message = error instanceof Error ? error.message : String(error);
            void dotNetImageReceiverRef.invokeMethodAsync('HandleImageProcessingError', message).catch(() => undefined);
        }
    }, 0);
}
