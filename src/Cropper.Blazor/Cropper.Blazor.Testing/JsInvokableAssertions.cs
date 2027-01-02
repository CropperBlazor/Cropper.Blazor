using System;
using System.Reflection;
using FluentAssertions;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Testing
{
    public static class JsInvokableAssertions
    {
        public static void AssertJsInvokable(Type targetType, string methodName)
        {
            ArgumentNullException.ThrowIfNull(targetType);

            MethodInfo? method = targetType.GetMethod(methodName);
            method.Should().NotBeNull($"expected public method '{methodName}' on '{targetType.Name}'");

            JSInvokableAttribute attribute = method!.GetCustomAttribute<JSInvokableAttribute>();
            attribute.Should().NotBeNull($"expected [JSInvokable] attribute on '{targetType.Name}.{methodName}'");
        }
    }
}

