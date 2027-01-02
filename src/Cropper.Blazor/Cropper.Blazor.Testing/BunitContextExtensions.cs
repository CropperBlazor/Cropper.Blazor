using System;
using Bunit;
using Microsoft.AspNetCore.Components;

#if NET8_0_OR_GREATER
using TestContext = Bunit.BunitContext;
#endif

namespace Cropper.Blazor.Testing
{
    public static class BunitContextExtensions
    {
        public static IRenderedComponent<T> GetIRenderedComponent<T>(this TestContext testContext) where T : IComponent
        {
#if NET8_0_OR_GREATER
            return testContext
                .Render<T>();
#else
            return testContext
                .RenderComponent<T>();
#endif
        }

        public static IRenderedComponent<T> GetIRenderedComponent<T>(this TestContext testContext, Action<ComponentParameterCollectionBuilder<T>> actionParameters) where T : IComponent
        {
#if NET8_0_OR_GREATER
            return testContext
                .Render<T>(actionParameters);
#else
            return testContext
                .RenderComponent<T>(actionParameters);
#endif
        }

        public static void ReRender<TComponent>(
            this IRenderedComponent<TComponent> component,
            Action<ComponentParameterCollectionBuilder<TComponent>> parameters)
            where TComponent : IComponent
        {
#if NET8_0_OR_GREATER
            component.Render(parameters);
#else
            component.SetParametersAndRender(parameters);
#endif
        }

        public static void DisposeTestContext(this TestContext testContext)
        {
#if NET6_0 || NET7_0
            testContext.DisposeComponents();
#endif

            testContext.Dispose();
        }
    }

    public sealed class BunitContextScope : IDisposable
    {
        public TestContext Context { get; } = new();

        public void Dispose()
        {
            Context.DisposeTestContext();
        }
    }
}
