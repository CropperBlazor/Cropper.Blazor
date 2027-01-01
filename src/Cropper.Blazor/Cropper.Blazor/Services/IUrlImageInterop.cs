using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Exceptions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Cropper.Blazor.Services
{
    /// <summary>
    /// Provides JavaScript interop functionality for working with image URLs in Blazor.
    /// <br/>
    /// Supports non-blocking creation of browser Object URLs via <see cref="ImageReceiver"/>
    /// (both zero-copy from an HTML file input element and chunked streaming from <see cref="IBrowserFile"/> or <see cref="Stream"/>)
    /// and revoking Object URLs when no longer needed.
    /// </summary>
    public interface IUrlImageInterop : IBaseJsInterop
    {
        /// <summary>
        /// Streams an <see cref="IBrowserFile"/> in the background without blocking the UI thread
        /// and delivers the resulting UTF-8 browser Object URL via <see cref="ImageReceiver"/>.
        /// </summary>
        /// <param name="imageFile">The <see cref="IBrowserFile"/> to stream to JavaScript.</param>
        /// <param name="maxAllowedSize">The maximum number of bytes that can be supplied by the stream. Defaults to 500 KB.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="imageFile"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL chunks.</returns>
        ValueTask<ImageReceiver> GetImageUsingStreamingInBackgroundAsync(
            IBrowserFile imageFile,
            long maxAllowedSize = CropperInteropDefaults.DefaultMaxAllowedFileSize,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);

        /// <summary>
        /// Streams a readable <see cref="Stream"/> in the background without blocking the UI thread
        /// and delivers the resulting UTF-8 browser Object URL via <see cref="ImageReceiver"/>.
        /// </summary>
        /// <param name="imageStream">The readable <see cref="Stream"/> containing image data.</param>
        /// <param name="leaveOpen">If <c>false</c>, disposes <paramref name="imageStream"/> once JavaScript finishes reading it.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="imageStream"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL chunks.</returns>
        ValueTask<ImageReceiver> GetImageUsingStreamingInBackgroundAsync(
            Stream imageStream,
            bool leaveOpen = true,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);

        /// <summary>
        /// Streams an <see cref="IBrowserFile"/> in the background without blocking the UI thread
        /// and returns the created browser <c>blob:</c> Object URL string.
        /// Call <see cref="RevokeObjectUrlAsync"/> when the Object URL is no longer needed.
        /// </summary>
        /// <param name="imageFile">The <see cref="IBrowserFile"/> to stream to JavaScript.</param>
        /// <param name="maxAllowedSize">The maximum number of bytes that can be supplied by the stream. Defaults to 500 KB.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="imageFile"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="ImageProcessingException">Thrown when creating or receiving the browser Object URL fails.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        ValueTask<string> GetImageObjectUrlUsingStreamingAsync(
            IBrowserFile imageFile,
            long maxAllowedSize = CropperInteropDefaults.DefaultMaxAllowedFileSize,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);

        /// <summary>
        /// Streams a readable <see cref="Stream"/> in the background without blocking the UI thread
        /// and returns the created browser <c>blob:</c> Object URL string.
        /// Call <see cref="RevokeObjectUrlAsync"/> when the Object URL is no longer needed.
        /// </summary>
        /// <param name="imageStream">The readable <see cref="Stream"/> containing image data.</param>
        /// <param name="leaveOpen">If <c>false</c>, disposes <paramref name="imageStream"/> once JavaScript finishes reading it.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="imageStream"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="ImageProcessingException">Thrown when creating or receiving the browser Object URL fails.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        ValueTask<string> GetImageObjectUrlUsingStreamingAsync(
            Stream imageStream,
            bool leaveOpen = true,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);

        /// <summary>
        /// Creates a browser Object URL directly from a selected file on an HTML <c>&lt;input type="file"&gt;</c> element
        /// with zero byte copying across the .NET/JavaScript boundary, delivering the UTF-8 Object URL via <see cref="ImageReceiver"/>.
        /// Works identically across Blazor WebAssembly, Blazor Server, and Blazor Hybrid.
        /// </summary>
        /// <param name="inputFileElement">The <see cref="ElementReference"/> pointing to the HTML file input element (e.g. <c>InputFile.Element</c>).</param>
        /// <param name="fileIndex">The zero-based index of the selected file in <c>input.files</c>. Defaults to <c>0</c>.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="fileIndex"/> is negative or <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL chunks.</returns>
        ValueTask<ImageReceiver> GetImageFromInputElementInBackgroundAsync(
            ElementReference inputFileElement,
            int fileIndex = CropperInteropDefaults.DefaultFileIndex,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);

        /// <summary>
        /// Creates a browser Object URL directly from a selected file on an HTML <c>&lt;input type="file"&gt;</c> element
        /// with zero byte copying across the .NET/JavaScript boundary and returns the created UTF-8 Object URL string.
        /// Call <see cref="RevokeObjectUrlAsync"/> when the Object URL is no longer needed.
        /// </summary>
        /// <param name="inputFileElement">The <see cref="ElementReference"/> pointing to the HTML file input element (e.g. <c>InputFile.Element</c>).</param>
        /// <param name="fileIndex">The zero-based index of the selected file in <c>input.files</c>. Defaults to <c>0</c>.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="fileIndex"/> is negative or <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="ImageProcessingException">Thrown when creating or receiving the browser Object URL fails.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        ValueTask<string> GetImageObjectUrlFromInputElementAsync(
            ElementReference inputFileElement,
            int fileIndex = CropperInteropDefaults.DefaultFileIndex,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);

        /// <summary>
        /// Streams the raw bytes of the selected file on an HTML <c>&lt;input type="file"&gt;</c> element in chunks
        /// in the background via <see cref="ImageReceiver"/> without blocking the UI thread.
        /// </summary>
        /// <param name="inputElement">The <see cref="ElementReference"/> pointing to the HTML file input element (e.g. <c>InputFile.Element</c>).</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering file chunks to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the streamed file byte chunks.</returns>
        ValueTask<ImageReceiver> ReadInputFileInChunksInBackgroundAsync(
            ElementReference inputElement,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);

        /// <summary>
        /// Releases a previously created browser Object URL (<c>blob:</c>) in a non-blocking, zero-copy manner.
        /// Performs a zero-interop fast-path no-op when <paramref name="url"/> is null, empty, or does not start with <c>blob:</c>,
        /// and safely ignores circuit teardown exceptions during Blazor Server disposal.
        /// </summary>
        /// <param name="url">A string representing an object URL.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask RevokeObjectUrlAsync(
            string? url,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Reads the <c>src</c> attribute directly from a browser DOM element (such as <c>&lt;img&gt;</c> or <c>&lt;cropper-image&gt;</c>)
        /// and revokes it in JavaScript only when it starts with <c>blob:</c>, without transferring the URL string across the .NET/JavaScript boundary.
        /// Performs a zero-interop fast-path no-op when <paramref name="element"/> is uninitialized (empty <see cref="ElementReference.Id"/>)
        /// and safely ignores circuit teardown exceptions during Blazor Server disposal.
        /// </summary>
        /// <param name="element">The <see cref="ElementReference"/> pointing to the DOM element whose <c>blob:</c> <c>src</c> should be revoked.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask RevokeObjectUrlFromElementAsync(
            ElementReference element,
            CancellationToken cancellationToken = default);
    }
}
