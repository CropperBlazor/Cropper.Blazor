using Microsoft.JSInterop;

namespace Cropper.Blazor.Demo.Shared.Extensions
{
    internal static class SafeJsExtensions
    {
        public static async ValueTask TryInvokeVoidAsync(
            this IJSRuntime? jsRuntime,
            string identifier,
            params object?[] args)
        {
            if (jsRuntime is null)
            {
                return;
            }

            try
            {
                await jsRuntime.InvokeVoidAsync(identifier, args);
            }
            catch (JSDisconnectedException)
            {
            }
            catch (TaskCanceledException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }
}
