using System;
using System.Threading.Tasks;
using Bogus;
using Bunit;
using Cropper.Blazor.Testing;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.UnitTests.TestSupport
{
    public abstract class JsInteropTestBase : BunitTestBase
    {
        protected const string PathToCropperModule = "_content/Cropper.Blazor/cropperJsInterop.min.js";
        protected static string DefaultPathToCropperModule => $"http://localhost/{PathToCropperModule}";

        protected readonly Faker _faker = new();

        protected static ElementReference CreateElementRef() => new(Guid.NewGuid().ToString());

        protected void SetupCropperModule(string? pathToCropperModule = null)
        {
            _testContext.JSInterop.SetupModule(pathToCropperModule ?? DefaultPathToCropperModule);
        }

        protected async Task SetupVoidAndVerifyAsync(
            string identifier,
            Func<Task> act,
            params object?[] expectedArguments)
        {
            SetupCropperModule();
            _testContext.JSInterop
                .SetupVoid(identifier, expectedArguments)
                .SetVoidResult();

            await act();

            _testContext.JSInterop.VerifyInvoke(identifier, 1);
        }

        protected async Task<TResult> SetupResultAndVerifyAsync<TResult>(
            string identifier,
            TResult expectedResult,
            Func<Task<TResult>> act,
            params object?[] expectedArguments)
        {
            SetupCropperModule();
            _testContext.JSInterop
                .Setup<TResult>(identifier, expectedArguments)
                .SetResult(expectedResult);

            TResult result = await act();

            _testContext.JSInterop.VerifyInvoke(identifier, 1);
            return result;
        }
    }
}

