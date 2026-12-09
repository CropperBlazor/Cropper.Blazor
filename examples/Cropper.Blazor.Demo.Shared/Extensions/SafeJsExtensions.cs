using Cropper.Blazor.Services;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Demo.Shared.Extensions
{
    internal static class SafeJsExtensions
    {
        public static async ValueTask TryRevokeObjectUrlAsync(
            this IUrlImageInterop? urlImageInterop,
            string? url)
        {
            if (urlImageInterop is null || string.IsNullOrEmpty(url))
            {
                return;
            }

            try
            {
                await urlImageInterop.RevokeObjectUrlAsync(url);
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
