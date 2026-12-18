using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Extensions
{
    internal static class NavigationManagerExtensions
    {
        /// <summary>
        /// Gets the section part of the documentation page
        /// Ex: /components/button;  "components" is the section
        /// </summary>
        public static string GetSection(this NavigationManager navMan)
        {
            string relativePath = GetRelativePathWithoutQueryOrFragment(navMan);
            string? firstElement = relativePath
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault();

            return firstElement ?? string.Empty;
        }

        /// <summary>
        /// Gets the link of the component on the documentation page
        /// Ex: api/button; "button" is the component link, and "api" is the section
        /// </summary>
        public static string GetComponentLink(this NavigationManager navMan)
        {
            string relativePath = GetRelativePathWithoutQueryOrFragment(navMan);
            string? secondElement = relativePath
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .ElementAtOrDefault(1);
            return secondElement ?? string.Empty;
        }

        private static string GetRelativePathWithoutQueryOrFragment(NavigationManager navMan)
        {
            string relativePath = navMan.ToBaseRelativePath(navMan.Uri);
            int separatorIndex = relativePath.IndexOfAny(['?', '#']);

            return separatorIndex >= 0 ? relativePath[..separatorIndex] : relativePath;
        }

        /// <summary>
        /// Determines if the current page is the base page
        /// </summary>
        public static bool IsHomePage(this NavigationManager navMan)
        {
            return navMan.Uri == navMan.BaseUri;
        }
    }
}
