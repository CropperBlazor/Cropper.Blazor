using Bogus;
using Cropper.Blazor.Models;
using Microsoft.JSInterop;
using Moq;
using Xunit;

namespace Cropper.Blazor.UnitTests.Models
{
    public class CroppedCanvas_Should
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Verify_Dispose(bool hasReference)
        {
            // arrange
            Mock<IJSObjectReference> mockJsObjectReference = new();
            IJSObjectReference? jsObjectReference = hasReference ? mockJsObjectReference.Object : null;
            Times expectedTimes = hasReference ? Times.Once() : Times.Never();

            CroppedCanvas croppedCanvas = new Faker<CroppedCanvas>()
                .CustomInstantiator(f => new CroppedCanvas(jsObjectReference!));

            // act
            croppedCanvas.Dispose();

            // assert
            mockJsObjectReference.Verify(c => c.DisposeAsync(), expectedTimes);
        }
    }
}
