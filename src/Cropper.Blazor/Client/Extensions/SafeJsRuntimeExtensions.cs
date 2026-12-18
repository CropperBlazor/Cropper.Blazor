using Microsoft.JSInterop;

namespace Cropper.Blazor.Client.Extensions
{
    /// <summary>
    /// Safe JS interop extension helpers that guard against circuit disconnects, cancellations, and JS exceptions.
    /// </summary>
    internal static class SafeJsRuntimeExtensions
    {
        public static async ValueTask<bool> TryInvokeVoidAsync(
            this IJSRuntime? jsRuntime,
            string identifier,
            params object?[] args)
        {
            if (jsRuntime is null)
            {
                return false;
            }

            try
            {
                await jsRuntime.InvokeVoidAsync(identifier, args);
                return true;
            }
            catch (JSException)
            {
                return false;
            }
            catch (JSDisconnectedException)
            {
                return false;
            }
            catch (TaskCanceledException)
            {
                return false;
            }
            catch (ObjectDisposedException)
            {
                return false;
            }
        }
    }
}

