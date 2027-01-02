using System;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Extensions
{
    /// <summary>
    /// Provides internal helpers for safely executing JavaScript interop operations that may
    /// fail with circuit-disconnect or disposal exceptions during component teardown.
    /// </summary>
    internal static class SafeJsInterop
    {
        internal static async ValueTask TryIgnoreDisconnectAsync(Func<ValueTask> action)
        {
            try
            {
                await action();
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
            catch (InvalidOperationException)
            {
            }
        }

        internal static async Task TryIgnoreDisconnectAsync(Func<Task> action)
        {
            try
            {
                Task? task = action();

                if (task is not null)
                {
                    await task;
                }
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
            catch (InvalidOperationException)
            {
            }
        }
    }
}

