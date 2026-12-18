using Microsoft.Extensions.DependencyInjection;

namespace Cropper.Blazor.Testing
{
    public static class ServiceDescriptionExtensions
    {
        public static bool TryIs<TService, TInstance>(
            this ServiceDescriptor serviceDescriptor,
            ServiceLifetime lifetime)
        {
            return serviceDescriptor.ServiceType == typeof(TService)
                && serviceDescriptor.ImplementationType == typeof(TInstance)
                && serviceDescriptor.Lifetime == lifetime;
        }

        public static bool Is<TService, TInstance>(
            this ServiceDescriptor serviceDescriptor,
            ServiceLifetime lifetime)
        {
            return serviceDescriptor.ServiceType == typeof(TService)
                && (serviceDescriptor.ImplementationType == typeof(TInstance)
                    || serviceDescriptor.ImplementationInstance is TInstance
                    || (serviceDescriptor.ImplementationFactory is not null
                        && typeof(TInstance).IsAssignableFrom(serviceDescriptor.ImplementationFactory.Method.ReturnType)))
                && serviceDescriptor.Lifetime == lifetime;
        }
    }
}
