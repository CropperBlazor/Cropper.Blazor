using System;
using System.Threading.Tasks;
using Cropper.Blazor.Extensions;
using FluentAssertions;
using Xunit;

namespace Cropper.Blazor.UnitTests.Extensions
{
    public class SafeJsInterop_Should
    {
        [Fact]
        public async Task TryIgnoreDisconnectAsync_ValueTask_Should_Swallow_InvalidOperationException()
        {
            // arrange
            Func<Task> act = async () => await SafeJsInterop.TryIgnoreDisconnectAsync(
                () => ValueTask.FromException(new InvalidOperationException("JS interop unavailable during prerendering.")));

            // act & assert
            await act.Should().NotThrowAsync();
        }

        [Fact]
        public async Task TryIgnoreDisconnectAsync_Task_Should_Swallow_InvalidOperationException()
        {
            // arrange
            Func<Task> act = async () => await SafeJsInterop.TryIgnoreDisconnectAsync(
                () => Task.FromException(new InvalidOperationException("JS interop unavailable during prerendering.")));

            // act & assert
            await act.Should().NotThrowAsync();
        }

        [Fact]
        public async Task TryIgnoreDisconnectAsync_Task_Should_Handle_Null_Task()
        {
            // arrange
            Func<Task> act = async () => await SafeJsInterop.TryIgnoreDisconnectAsync(() => (Task)null!);

            // act & assert
            await act.Should().NotThrowAsync();
        }
    }
}

