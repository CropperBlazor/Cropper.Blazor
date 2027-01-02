using System.Text.RegularExpressions;

namespace Cropper.Blazor.Client.Compiler
{
    public static partial class StringExtensions
    {

        public static string ToLfLineEndings(this string self)
        {
            if (self == null)
                return null;
            return CrLfRegex().Replace(self, "\n");
        }

        [GeneratedRegex(@"\r?\n")]
        private static partial Regex CrLfRegex();
    }
}
