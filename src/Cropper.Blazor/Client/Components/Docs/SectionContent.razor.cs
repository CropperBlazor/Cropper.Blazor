using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Text.RegularExpressions;
using System.Web;
using Cropper.Blazor.Client.Models;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;

namespace Cropper.Blazor.Client.Components.Docs;

public partial class SectionContent : IBrowserViewportObserver, IAsyncDisposable
{
    private static readonly FrozenDictionary<string, string> ResourceNameMap = BuildResourceNameMap();
    private static readonly ConcurrentDictionary<string, string> RawHtmlCache = new(StringComparer.Ordinal);

    [Inject] protected IJsApiService? JsApiService { get; set; }
    [Inject] IBrowserViewportService BreakpointService { get; set; } = null!;

    protected string ClassName =>
        new CssBuilder("docs-section-content")
            .AddClass($"outlined", Outlined && ChildContent != null)
            .AddClass($"darken", DarkenBackground)
            .AddClass("show-code", HasCode && IsCodeVisible)
            .AddClass(Class)
            .Build();

    protected string ToolbarClassName =>
        new CssBuilder("docs-section-content-toolbar")
            .AddClass($"outlined", Outlined && ChildContent != null)
            .AddClass("darken", ChildContent == null && Codes != null && Codes.Any())
            .Build();

    protected string InnerClassName =>
        new CssBuilder("docs-section-content-inner")
            .AddClass($"relative d-flex flex-grow-1 flex-wrap justify-center align-center", !Block)
            .AddClass($"d-block mx-auto", Block)
            .AddClass($"mud-width-full", Block && FullWidth)
            .AddClass("pa-8", !HasCode)
            .AddClass("px-8 pb-8 pt-2", HasCode)
            .Build();

    protected string SourceClassName =>
        new CssBuilder("docs-section-source")
            .AddClass($"outlined", Outlined && ChildContent != null)
            .AddClass("show-code", HasCode && IsCodeVisible)
            .AddClass(ShowCodeClass)
            .Build();

    [Parameter] public string Style { get; set; } = null!;
    [Parameter] public string Class { get; set; } = string.Empty;
    [Parameter] public string ShowCodeClass { get; set; } = string.Empty;
    [Parameter] public bool DarkenBackground { get; set; }
    [Parameter] public bool Outlined { get; set; } = true;
    [Parameter] public bool ShowCode { get; set; } = true;
    [Parameter] public bool Block { get; set; }
    [Parameter] public bool FullWidth { get; set; }
    [Parameter] public Type? Code { get; set; }
    [Parameter] public string HighLight { get; set; } = string.Empty;
    [Parameter] public IEnumerable<CodeFile>? Codes { get; set; } = null;
    [Parameter] public RenderFragment ChildContent { get; set; } = null!;
    [Parameter] public bool IsOnlySingleSectionCode { get; set; } = false;

    private bool HasCode;
    private bool IsCodeVisible = true;
    private bool PreviousShowCode = true;
    public string ActiveCode = string.Empty;

    private bool IsVerticalAlign = false;
    private string? CachedCodeKey;
    private string? CachedHighLight;
    private MarkupString CachedCodeMarkup;

    Guid IBrowserViewportObserver.Id { get; } = Guid.NewGuid();

    private static FrozenDictionary<string, string> BuildResourceNameMap()
    {
        const string suffix = "Code.html";
        Dictionary<string, string> map = new(StringComparer.Ordinal);

        foreach (string resourceName in typeof(SectionContent).Assembly.GetManifestResourceNames())
        {
            if (!resourceName.EndsWith(suffix, StringComparison.Ordinal))
            {
                continue;
            }

            int withoutSuffixLength = resourceName.Length - suffix.Length;
            int lastDot = resourceName.LastIndexOf('.', withoutSuffixLength - 1);
            if (lastDot < 0)
            {
                continue;
            }

            string codeName = resourceName.Substring(lastDot + 1, withoutSuffixLength - lastDot - 1);
            map.TryAdd(codeName, resourceName);
        }

        return map.ToFrozenDictionary(StringComparer.Ordinal);
    }

    protected override void OnParametersSet()
    {
        if (ShowCode != PreviousShowCode)
        {
            PreviousShowCode = ShowCode;
            IsCodeVisible = ShowCode;
        }

        if (Codes != null && Codes.Any())
        {
            HasCode = true;
            if (string.IsNullOrEmpty(ActiveCode) || !Codes.Any(codeFile => string.Equals(codeFile.Code.Name, ActiveCode, StringComparison.Ordinal)))
            {
                ActiveCode = Codes.First().Code.Name;
            }
        }
        else if (Code is not null)
        {
            HasCode = true;
            if (!string.Equals(ActiveCode, Code.Name, StringComparison.Ordinal))
            {
                ActiveCode = Code.Name;
            }
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await BreakpointService!.SubscribeAsync(this, fireImmediately: true);
        }

        await base.OnAfterRenderAsync(firstRender);
    }

    public void OnShowCode()
    {
        IsCodeVisible = !IsCodeVisible;
    }

    public void SetActiveCode(string value)
    {
        ActiveCode = value;
    }

    private string GetActiveCode(string value)
    {
        if (value == ActiveCode)
        {
            return "file-button active";
        }
        else
        {
            return "file-button";
        }
    }

    private async Task CopyTextToClipboardAsync()
    {
        await JsApiService!.CopyToClipboardAsync(HttpUtility.HtmlDecode(Snippets.GetCode(Code is null ? ActiveCode : Code.Name)));
    }

    private MarkupString GetCodeMarkup()
    {
        if (string.Equals(CachedCodeKey, ActiveCode, StringComparison.Ordinal) &&
            string.Equals(CachedHighLight, HighLight, StringComparison.Ordinal))
        {
            return CachedCodeMarkup;
        }

        string markup = BuildCodeMarkup(ActiveCode);
        CachedCodeKey = ActiveCode;
        CachedHighLight = HighLight;
        CachedCodeMarkup = new MarkupString(markup);

        return CachedCodeMarkup;
    }

    private string BuildCodeMarkup(string code)
    {
        try
        {
            if (!ResourceNameMap.TryGetValue(code, out string? key))
            {
                throw new KeyNotFoundException($"'.{code}Code.html' code not exist");
            }

            string read = RawHtmlCache.GetOrAdd(code, _ =>
            {
                using Stream? stream = typeof(SectionContent).Assembly.GetManifestResourceStream(key);
                if (stream is null)
                {
                    throw new KeyNotFoundException($"'.{code}Code.html' stream not found");
                }

                using StreamReader reader = new(stream);
                return reader.ReadToEnd();
            });

            if (!string.IsNullOrEmpty(HighLight))
            {
                if (HighLight.Contains(','))
                {
                    foreach (string value in HighLight.Split(','))
                    {
                        read = Regex.Replace(read, $"{Regex.Escape(value.Trim())}(?=\\s|\")", "<mark>$&</mark>");
                    }
                }
                else
                {
                    read = Regex.Replace(read, $"{Regex.Escape(HighLight)}(?=\\s|\")", "<mark>$&</mark>");
                }
            }

            return read;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"{ex.Message}, {ex.StackTrace}");
            return string.Empty;
        }
    }

    public async Task NotifyBrowserViewportChangeAsync(BrowserViewportEventArgs browserViewportEventArgs)
    {
        bool isVertical = browserViewportEventArgs.BrowserWindowSize.Width < 600;
        if (IsVerticalAlign == isVertical)
        {
            return;
        }

        IsVerticalAlign = isVertical;
        await InvokeAsync(StateHasChanged);
    }

    public async ValueTask DisposeAsync()
    {
        await BreakpointService.UnsubscribeAsync(this);
        GC.SuppressFinalize(this);
    }
}
