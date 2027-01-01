using System;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.ModuleOptions;
using Cropper.Blazor.Services;
using Cropper.Blazor.Testing;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace Cropper.Blazor.UnitTests.Extensions
{
    public class ServiceCollectionExtensions_Should
    {
        public static TheoryData<CropperJsInteropOptions?> TestData_AddCropper_Service => new()
        {
            null,
            new CropperJsInteropOptions()
        };

        [Fact]
        public void Throw_ArgumentNullException_When_ServiceCollection_Is_Null()
        {
            Action act = () => ((IServiceCollection)null!).AddCropper();

            act.Should().Throw<ArgumentNullException>().WithParameterName("services");
        }

        [Theory]
        [MemberData(nameof(TestData_AddCropper_Service))]
        public void Verify_Cropper_Service_Is_Registered(CropperJsInteropOptions? cropperJsInteropOptions)
        {
            // arrange
            Mock<IServiceCollection> serviceCollection = new();
            ServiceCollectionVerifier verifier = new(serviceCollection);

            // act
            serviceCollection.Object.AddCropper(cropperJsInteropOptions);

            // assert
            verifier.ContainsSingletonService<ICropperJsInteropOptions, CropperJsInteropOptions>();
            verifier.TryContainsScopedService<IUrlImageInterop, UrlImageInterop>();
            verifier.TryContainsScopedService<ICropperJsInterop, CropperJsInterop>();
        }
    }
}
