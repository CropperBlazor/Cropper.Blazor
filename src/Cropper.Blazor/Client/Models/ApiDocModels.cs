namespace Cropper.Blazor.Client.Models;

public enum ApiContractKind
{
    Component,
    ComponentContract,
    Enum,
    Interface,
    Helper,
    Contract
}

public sealed record ApiTypeLinkDoc(
    string DisplayText,
    string? Href,
    bool IsExternal);

public sealed record ApiTypeDisplayDoc(
    string DisplayText,
    string HtmlLink,
    bool IsEnum,
    bool ShowEnumTooltip,
    string[] EnumTooltipLines);

public sealed record ApiExceptionDoc(
    string TypeName,
    string? Href,
    string DescriptionHtml);

public sealed record ApiPropertyDoc(
    string Name,
    ApiTypeDisplayDoc Type,
    string DefaultValue,
    string DescriptionHtml,
    bool IsTwoWay,
    string RemarksHtml = "",
    IReadOnlyList<ApiExceptionDoc>? Exceptions = null,
    string? JsonPropertyName = null)
{
    public IReadOnlyList<ApiExceptionDoc> Exceptions { get; init; } = Exceptions ?? [];
}

public sealed record ApiEventCallbackDoc(
    string Name,
    string FormattedTypeHtml,
    string DescriptionHtml,
    bool IsTwoWay);

public sealed record ApiParameterDoc(
    string TypeHtml,
    string Name,
    string DescriptionHtml);

public sealed record ApiConstructorDoc(
    string Signature,
    string WarningSignatureMessage,
    ApiParameterDoc[] Parameters,
    string DescriptionHtml,
    string RemarksHtml = "",
    IReadOnlyList<ApiExceptionDoc>? Exceptions = null)
{
    public IReadOnlyList<ApiExceptionDoc> Exceptions { get; init; } = Exceptions ?? [];
}

public sealed record ApiMethodDoc(
    string Signature,
    string WarningSignatureMessage,
    bool IsJsInvokable,
    ApiParameterDoc[] Parameters,
    string ReturnHtml,
    string DescriptionHtml,
    string RemarksHtml = "",
    IReadOnlyList<ApiExceptionDoc>? Exceptions = null)
{
    public IReadOnlyList<ApiExceptionDoc> Exceptions { get; init; } = Exceptions ?? [];
}

public sealed record ApiContractDoc(
    string RouteKey,
    string DisplayName,
    ApiContractKind Kind,
    bool IsContract,
    bool IsHelper,
    string Namespace,
    string DeclarationSignature,
    string? PageLinkHref,
    string? PageLinkDescription,
    string DescriptionHtml,
    string RemarksHtml,
    ApiParameterDoc[] TypeParameters,
    ApiTypeLinkDoc[] InheritanceChain,
    ApiTypeLinkDoc[] ImplementedInterfaces,
    ApiTypeLinkDoc[] DerivedTypes,
    ApiConstructorDoc[] Constructors,
    ApiPropertyDoc[] Properties,
    bool ShowPropertiesDescription,
    ApiEventCallbackDoc[] EventCallbacks,
    ApiMethodDoc[] Methods);

