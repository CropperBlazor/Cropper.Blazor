using System.ComponentModel;
using System.Reflection;

namespace Cropper.Blazor.Sitemap.Generator.Extensions
{
    public static class ReflectionExtensions
    {
        public static string GetDescription(this Enum value)
        {
            FieldInfo? field = value.GetType().GetField(value.ToString());

            DescriptionAttribute? attribute
                    = field is not null
                        ? Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute)) as DescriptionAttribute
                        : null;

            return attribute == null ? value.ToString() : attribute.Description;
        }
    }
}
