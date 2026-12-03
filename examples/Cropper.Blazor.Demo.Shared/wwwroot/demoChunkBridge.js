window.cropperDemoStreamFileInChunks = (inputElement, dotNetImageReceiverRef, maximumReceiveChunkSize, fallbackSrc) => {
    const file = inputElement && inputElement.files ? inputElement.files[0] : null;
    const chunkSize = maximumReceiveChunkSize ?? undefined;

    if (file) {
        setTimeout(() => {
            window.cropper.readBlobInChunks(file, dotNetImageReceiverRef, chunkSize);
        }, 0);
        return;
    }

    if (!fallbackSrc) {
        dotNetImageReceiverRef.invokeMethodAsync("HandleImageProcessingError", "No file selected on input element.");
        return;
    }

    setTimeout(async () => {
        try {
            const response = await fetch(fallbackSrc, { mode: "cors" });
            if (!response.ok) {
                throw new Error(`Failed to fetch image (${response.status}): ${fallbackSrc}`);
            }

            const blob = await response.blob();
            await window.cropper.readBlobInChunks(blob, dotNetImageReceiverRef, chunkSize);
        } catch (error) {
            const message = error instanceof Error ? error.message : String(error);
            await dotNetImageReceiverRef.invokeMethodAsync("HandleImageProcessingError", message);
        }
    }, 0);
};
