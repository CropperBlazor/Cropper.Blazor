using System;
using Microsoft.Extensions.DependencyInjection;

#if NET8_0_OR_GREATER
using FakeNavigationManager = Bunit.TestDoubles.BunitNavigationManager;
using TestContext = Bunit.BunitContext;
#else
using Bunit;
using Bunit.TestDoubles;
#endif

namespace Cropper.Blazor.Testing
{
    public abstract class BunitTestBase : IDisposable
    {
        protected readonly TestContext _testContext;

        protected BunitTestBase()
        {
            _testContext = new TestContext();
        }

        protected FakeNavigationManager NavigationManager =>
            _testContext.Services.GetRequiredService<FakeNavigationManager>();

        public void Dispose()
        {
            _testContext.DisposeTestContext();
            GC.SuppressFinalize(this);
        }
    }
}

