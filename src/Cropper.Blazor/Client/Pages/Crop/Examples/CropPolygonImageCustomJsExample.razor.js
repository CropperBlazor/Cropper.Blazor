export function getPolygonImageObjectUrlInBackground(sourceCanvas, path, dotNetImageReceiverRef, maximumReceiveChunkSize) {
    setTimeout(() => {
        try {
            const createdCanvas = document.createElement('canvas');
            const contextCanvas = createdCanvas.getContext('2d');
            if (!contextCanvas) {
                throw new Error('Failed to acquire 2D canvas rendering context.');
            }

            const widthCanvas = sourceCanvas.width;
            const heightCanvas = sourceCanvas.height;

            createdCanvas.width = widthCanvas;
            createdCanvas.height = heightCanvas;
            contextCanvas.imageSmoothingEnabled = true;
            contextCanvas.drawImage(sourceCanvas, 0, 0, widthCanvas, heightCanvas);
            contextCanvas.globalCompositeOperation = 'destination-in';

            contextCanvas.beginPath();
            contextCanvas.moveTo(path[0] * widthCanvas / 100, path[1] * heightCanvas / 100);
            for (let i = 2; i < path.length; i += 2) {
                contextCanvas.lineTo(path[i] * widthCanvas / 100, path[i + 1] * heightCanvas / 100);
            }
            contextCanvas.closePath();
            contextCanvas.fill();

            // Encode to Blob and deliver only a zero-copy blob: Object URL in 1 round-trip
            createdCanvas.toBlob(async (blob) => {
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
