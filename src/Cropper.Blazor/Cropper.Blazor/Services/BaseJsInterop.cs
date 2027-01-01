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
        private readonly bool _isBlazorServer;
        private readonly object _loadModuleLock = new();
        private Task? LoadModuleTask;
        private int DisposedState;

        /// <summary>
        /// JavaScript runtime interface for invoking JS functions from .NET.
        /// </summary>
        protected readonly IJSRuntime _jsRuntime;

        /// <summary>
        /// Reference to the loaded JavaScript module.
        /// </summary>
        protected volatile IJSObjectReference? Module = null;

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
            _jsRuntime = jsRuntime ?? throw new ArgumentNullException(nameof(jsRuntime));
            _navigationManager = navigationManager ?? throw new ArgumentNullException(nameof(navigationManager));
            _cropperJsInteropOptions = cropperJsInteropOptions ?? throw new ArgumentNullException(nameof(cropperJsInteropOptions));
            _isBlazorServer = string.Equals(
                _jsRuntime.GetType().Name,
                CropperInteropDefaults.RemoteJsRuntimeTypeName,
                StringComparison.OrdinalIgnoreCase);
        }

        /// <inheritdoc />
        public async Task TryLoadModuleAsync(CancellationToken cancellationToken = default)
        {
            if (Module is not null)
            {
                return;
            }

            Task loadTask;

            lock (_loadModuleLock)
            {
                if (Volatile.Read(ref DisposedState) != CropperInteropDefaults.StateInactive)
                {
                    return;
                }

                cancellationToken.ThrowIfCancellationRequested();

                if (LoadModuleTask is null || LoadModuleTask.IsFaulted || LoadModuleTask.IsCanceled)
                {
                    LoadModuleTask = LoadModuleCoreAsync();
                }

                loadTask = LoadModuleTask;
            }

            if (cancellationToken.CanBeCanceled)
            {
                await loadTask.WaitAsync(cancellationToken);
            }
            else
            {
                await loadTask;
            }
        }

        /// <summary>
        /// Load JavaScript object into .NET.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing any asynchronous operation.</returns>
        private async Task LoadModuleCoreAsync()
        {
            try
            {
                string globalPathToCropperModule = GetGlobalPathToCropperModule();

                IJSObjectReference loadedModule = await _jsRuntime.InvokeAsync<IJSObjectReference>(
                    CropperJsInteropMethods.ImportModule, CancellationToken.None, globalPathToCropperModule);

                bool disposeLateModule;

                lock (_loadModuleLock)
                {
                    disposeLateModule = Volatile.Read(ref DisposedState) != CropperInteropDefaults.StateInactive;

                    if (!disposeLateModule)
                    {
                        Module = loadedModule;
                    }
                }

                if (disposeLateModule)
                {
                    await SafeJsInterop.TryIgnoreDisconnectAsync(() => loadedModule.DisposeAsync());
                }
            }
            catch
            {
                lock (_loadModuleLock)
                {
                    LoadModuleTask = null;
                }

                throw;
            }
        }

        /// <summary>
        /// Ensures the JavaScript module is loaded and invokes the specified void JavaScript function.
        /// </summary>
        /// <param name="identifier">An identifier for the function to invoke.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="args">JSON-serializable arguments.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous invocation.</returns>
        protected ValueTask InvokeModuleVoidAsync(
            string identifier,
            CancellationToken cancellationToken,
            params object?[] args)
        {
            if (Module is not null)
            {
                return _jsRuntime.InvokeVoidAsync(identifier, cancellationToken, args);
            }

            return InvokeModuleVoidSlowAsync(identifier, cancellationToken, args);
        }

        private async ValueTask InvokeModuleVoidSlowAsync(
            string identifier,
            CancellationToken cancellationToken,
            object?[] args)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime.InvokeVoidAsync(identifier, cancellationToken, args);
        }

        /// <summary>
        /// Ensures the JavaScript module is loaded and invokes the specified JavaScript function.
        /// </summary>
        /// <typeparam name="TValue">The JSON-serializable return type.</typeparam>
        /// <param name="identifier">An identifier for the function to invoke.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="args">JSON-serializable arguments.</param>
        /// <returns>An instance of <typeparamref name="TValue"/> obtained by JSON-deserializing the return value.</returns>
        protected ValueTask<TValue> InvokeModuleAsync<TValue>(
            string identifier,
            CancellationToken cancellationToken,
            params object?[] args)
        {
            if (Module is not null)
            {
                return _jsRuntime.InvokeAsync<TValue>(identifier, cancellationToken, args);
            }

            return InvokeModuleSlowAsync<TValue>(identifier, cancellationToken, args);
        }

        private async ValueTask<TValue> InvokeModuleSlowAsync<TValue>(
            string identifier,
            CancellationToken cancellationToken,
            object?[] args)
        {
            await TryLoadModuleAsync(cancellationToken);

            return await _jsRuntime.InvokeAsync<TValue>(identifier, cancellationToken, args);
        }

        /// <summary>
        /// Default maximum receive chunk size (30 KB) automatically applied on Blazor Server
        /// so JS-to-.NET chunked frames remain safely below SignalR's default 32 KB message limit.
        /// </summary>
        protected const int DefaultBlazorServerMaximumReceiveChunkSize = CropperInteropDefaults.DefaultBlazorServerMaximumReceiveChunkSize;

        /// <inheritdoc />
        public bool IsBlazorServer => _isBlazorServer;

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
            if (_cropperJsInteropOptions.IsActiveGlobalPath && _cropperJsInteropOptions.IsActiveBaseUri)
            {
                throw new InvalidOperationException(CropperErrorMessages.ConflictingModulePathOptions);
            }

            if (_cropperJsInteropOptions.IsActiveGlobalPath)
            {
                if (string.IsNullOrWhiteSpace(_cropperJsInteropOptions.GlobalPathToCropperModule))
                {
                    throw new InvalidOperationException(CropperErrorMessages.EmptyGlobalPathToCropperModule);
                }

                return _cropperJsInteropOptions.GlobalPathToCropperModule.Trim();
            }

            if (string.IsNullOrWhiteSpace(_cropperJsInteropOptions.DefaultInternalPathToCropperModule))
            {
                throw new InvalidOperationException(CropperErrorMessages.EmptyDefaultInternalPathToCropperModule);
            }

            // Normalize OS-specific separators ('\' on Windows) to RFC 3986 '/' URL segments;
            // never use System.IO.Path.Combine for browser module URLs.
            string normalizedModulePath = _cropperJsInteropOptions.DefaultInternalPathToCropperModule
                .Trim()
                .Replace('\\', '/')
                .TrimStart('/');

            Uri baseUri = new(_navigationManager.BaseUri);
            string resolvedBase = _cropperJsInteropOptions.IsActiveBaseUri
                ? baseUri.GetLeftPart(UriPartial.Path).TrimEnd('/')
                : baseUri.GetHostName().TrimEnd('/');

            return new Uri(new Uri($"{resolvedBase}/"), normalizedModulePath).AbsoluteUri;
        }

        /// <summary>
        /// Called to dispose js module.
        /// </summary>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        protected virtual async ValueTask DisposeAsyncCore()
        {
            if (Interlocked.Exchange(ref DisposedState, CropperInteropDefaults.StateActive) != CropperInteropDefaults.StateInactive)
            {
                return;
            }

            IJSObjectReference? module;

            lock (_loadModuleLock)
            {
                module = Module;
                Module = null;
                LoadModuleTask = null;
            }

            if (module is not null)
            {
                await SafeJsInterop.TryIgnoreDisconnectAsync(() => module.DisposeAsync());
            }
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
