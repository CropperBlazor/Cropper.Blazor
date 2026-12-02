using System.Reflection;

namespace Cropper.Blazor.Client.Components.Docs
{
    public class ApiProperty
    {
        public string Name { get; set; } = string.Empty;
        public Type Type { get; set; } = typeof(object);
        public PropertyInfo? PropertyInfo { get; set; }
        public string Description { get; set; } = string.Empty;
        public object? Default { get; set; }
        public bool IsTwoWay { get; set; }
    }
}
