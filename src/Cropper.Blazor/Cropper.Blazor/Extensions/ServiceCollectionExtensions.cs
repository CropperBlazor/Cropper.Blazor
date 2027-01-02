using System;
using Cropper.Blazor.ModuleOptions;
using Cropper.Blazor.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Cropper.Blazor.Extensions
{
    /// <summary>
    /// Service collection extensions class.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Adds instances of <see cref="CropperJsInterop"/> and <see cref="UrlImageInterop"/> as scoped services,
        /// and registers <see cref="ICropperJsInteropOptions"/> as a singleton.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection"/> to add the Cropper.Blazor services to.</param>
        /// <param name="cropperJsInteropOptions">Optional module path configuration. When <see langword="null"/>, default internal module options are used.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> is <see langword="null"/>.</exception>
        /// <returns>The <see cref="IServiceCollection"/> so that additional calls can be chained.</returns>
        public static IServiceCollection AddCropper(this IServiceCollection services, CropperJsInteropOptions? cropperJsInteropOptions = null)
        {
            if (services is null)
            {
                throw new ArgumentNullException(nameof(services));
            }

            CropperJsInteropOptions options = cropperJsInteropOptions ?? new CropperJsInteropOptions();

            services.AddSingleton<ICropperJsInteropOptions, CropperJsInteropOptions>(_ => options);
            services.TryAddScoped<IUrlImageInterop, UrlImageInterop>();
            services.TryAddScoped<ICropperJsInterop, CropperJsInterop>();

            return services;
        }
    }
}
