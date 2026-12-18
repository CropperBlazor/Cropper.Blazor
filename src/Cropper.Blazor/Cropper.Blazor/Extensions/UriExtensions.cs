using System;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Cropper.Blazor.UnitTests")]

namespace Cropper.Blazor.Extensions
{
    internal static class UriExtensions
    {
        internal static string GetHostName(this Uri baseUri)
        {
            return baseUri.GetLeftPart(UriPartial.Authority);
        }
    }
}
