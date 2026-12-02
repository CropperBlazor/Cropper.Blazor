using System.Reflection;

namespace Cropper.Blazor.Client.Components.Docs
{
    public class ApiMethod
    {
        public string Signature { get; set; } = string.Empty;
        public string? WarningSignatureMessage { get; set; }
        public ParameterInfo Return { get; set; } = null!;
        public string Documentation { get; set; } = string.Empty;
        public MethodInfo MethodInfo { get; set; } = null!;
        public ParameterInfo[] Parameters { get; set; } = [];
        public bool IsJsInvokable { get; set; }
    }
}
