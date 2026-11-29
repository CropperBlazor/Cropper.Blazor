window.cropperDemoStreamFileInChunks = (inputElement, dotNetImageReceiverRef, maximumReceiveChunkSize) => {
    const file = inputElement && inputElement.files ? inputElement.files[0] : null;
    if (!file) {
        dotNetImageReceiverRef.invokeMethodAsync("HandleImageProcessingError", "No file selected on input element.");
        return;
    }

    setTimeout(() => {
        window.cropper.readBlobInChunks(file, dotNetImageReceiverRef, maximumReceiveChunkSize ?? undefined);
    }, 0);
};

