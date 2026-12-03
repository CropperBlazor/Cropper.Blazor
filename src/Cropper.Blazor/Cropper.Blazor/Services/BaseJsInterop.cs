using System;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.ModuleOptions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Services
{
    /// <summary>
    /// Provides a base implementation for JavaScript interop services used in Cropper.Blazor components.
    /// <br/>
    /// Handles loading of JS modules, managing interop references, and resolving paths to Cropper-related scripts.
    /// </summary>
    public abstract class BaseJsInterop : IBaseJsInterop
    {
        private readonly NavigationManager _navigationManager;
        private readonly ICropperJsInteropOptions _cropperJsInteropOptions;

        /// <summary>
        /// JavaScript runtime interface for invoking JS functions from .NET.
        /// </summary>
        protected readonly IJSRuntime _jsRuntime;

        /// <summary>
        /// Reference to the loaded JavaScript module.
        /// </summary>
        protected IJSObjectReference? Module = null;

        /// <summary>
        /// Implementation of the constructor.
        /// </summary>
        /// <param name="jsRuntime">The <see cref="IJSRuntime"/>.</param>
        /// <param name="navigationManager">The <see cref="NavigationManager"/>.</param>
        /// <param name="cropperJsInteropOptions">The <see cref="ICropperJsInteropOptions"/>.</param>
        public BaseJsInterop(
            IJSRuntime jsRuntime,
            NavigationManager navigationManager,
            ICropperJsInteropOptions cropperJsInteropOptions)
        {
            _jsRuntime = jsRuntime;
            _navigationManager = navigationManager;
            _cropperJsInteropOptions = cropperJsInteropOptions;
        }

        /// <summary>
        /// Try load JavaScript object into .NET when module empty.
        /// </summary>
        /// <param name="cancellationToken">
        /// The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.
        /// </param>
        /// <returns>A <see cref="Task"/> representing any asynchronous operation.</returns>
        public async Task TryLoadModuleAsync(CancellationToken cancellationToken = default)
        {
            if (Module is null)
            {
                await LoadModuleAsync(cancellationToken);
            }
        }

        /// <summary>
        /// Load JavaScript object into .NET.
        /// </summary>
        /// <param name="cancellationToken">
        /// The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.
        /// </param>
        /// <returns>A <see cref="Task"/> representing any asynchronous operation.</returns>
        private async Task LoadModuleAsync(CancellationToken cancellationToken = default)
        {
            string globalPathToCropperModule = GetGlobalPathToCropperModule();

            Module = await _jsRuntime.InvokeAsync<IJSObjectReference>(
                CropperJsInteropMethods.ImportModule, cancellationToken, globalPathToCropperModule);
        }

        /// <summary>
        /// Default maximum receive chunk size (30 KB) automatically applied on Blazor Server
        /// so JS-to-.NET chunked frames remain safely below SignalR's default 32 KB message limit.
        /// </summary>
        protected const int DefaultBlazorServerMaximumReceiveChunkSize = CropperInteropDefaults.DefaultBlazorServerMaximumReceiveChunkSize;

        /// <summary>
        /// Determines whether the application is running in a Blazor Server environment
        /// by checking if the JavaScript runtime type is RemoteJSRuntime.
        /// </summary>
        /// <returns>
        /// True if running on Blazor Server; otherwise, false.
        /// </returns>
        public bool IsBlazorServer =>
            string.Equals(_jsRuntime.GetType().Name, CropperInteropDefaults.RemoteJsRuntimeTypeName, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Resolves the effective maximum receive chunk size, applying <see cref="DefaultBlazorServerMaximumReceiveChunkSize"/>
        /// automatically when running on Blazor Server and no explicit chunk size was provided.
        /// </summary>
        /// <param name="maximumReceiveChunkSize">The caller-supplied maximum chunk size in bytes, if any.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>The effective maximum receive chunk size in bytes, or <c>null</c> to use native chunking.</returns>
        protected int? ResolveMaximumReceiveChunkSize(int? maximumReceiveChunkSize = null)
        {
            if (maximumReceiveChunkSize is <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maximumReceiveChunkSize),
                    CropperErrorMessages.InvalidMaximumReceiveChunkSize);
            }

            return maximumReceiveChunkSize ?? (IsBlazorServer ? DefaultBlazorServerMaximumReceiveChunkSize : null);
        }

        /// <summary>
        /// Finds path to the cropper module.
        /// </summary>
        /// <returns>The path to the cropper module.</returns>
        private string GetGlobalPathToCropperModule()
        {
            if (_cropperJsInteropOptions.IsActiveGlobalPath)
            {
                return _cropperJsInteropOptions.GlobalPathToCropperModule;
            }
            else
            {
                Uri baseUri = new(_navigationManager.BaseUri);
                string hostName = baseUri.GetHostName();

                return $"{hostName.TrimEnd('/')}/{_cropperJsInteropOptions.DefaultInternalPathToCropperModule.TrimStart('/')}";
            }
        }

        /// <summary>
        /// Called to dispose js module.
        /// </summary>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        protected virtual async ValueTask DisposeAsyncCore()
        {
            if (Module is not null)
            {
                await Module.DisposeAsync();
            }

            Module = null;
        }

        /// <summary>
        /// Called to dispose this instance.
        /// </summary>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public virtual async ValueTask DisposeAsync()
        {
            await DisposeAsyncCore();
            GC.SuppressFinalize(this);
        }
    }
}
