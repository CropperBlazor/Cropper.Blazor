using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Text.RegularExpressions;
using System.Web;
using Cropper.Blazor.Client.Extensions;
using Cropper.Blazor.Client.Models;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;

namespace Cropper.Blazor.Client.Components.Docs;

public partial class SectionContent : IBrowserViewportObserver, IAsyncDisposable
{
    private const string TabRazor = "razor";
    private const string TabCSharp = "csharp";
    private const string TabCss = "css";
    private const string TabScopedCss = "scoped-css";
    private const string TabThemeVars = "theme-vars";
    private const string TabScript = "script";
    private const string TabFull = "full";

    private static readonly (string Key, string Label)[] OrderedTabDefinitions =
    [
        (TabRazor, "Razor"),
        (TabCSharp, "C#"),
        (TabCss, "Styles.css"),
        (TabScopedCss, "Scoped (.razor.css)"),
        (TabThemeVars, "Theme Variables"),
        (TabScript, "script.js"),
        (TabFull, "Full .razor"),
    ];

    private static readonly FrozenDictionary<string, string> ResourceNameMap = BuildResourceNameMap();
    private static readonly ConcurrentDictionary<string, string> RawHtmlCache = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, string>> ParsedPanesCache = new(StringComparer.Ordinal);

    [Inject] protected IJsApiService? JsApiService { get; set; }
    [Inject] IBrowserViewportService BreakpointService { get; set; } = null!;

    protected string ClassName =>
        new CssBuilder("docs-section-content")
            .AddClass("outlined", Outlined && ChildContent != null)
            .AddClass("darken", DarkenBackground)
            .AddClass("show-code", HasCode && IsCodeVisible)
            .AddClass(Class)
            .Build();

    protected string ToolbarClassName =>
        new CssBuilder("docs-section-content-toolbar")
            .AddClass("outlined", Outlined && ChildContent != null)
            .AddClass("darken", ChildContent == null && Codes != null && Codes.Any())
            .Build();

    protected string InnerClassName =>
        new CssBuilder("docs-section-content-inner")
            .AddClass("relative d-flex flex-grow-1 flex-wrap justify-center align-center", !Block)
            .AddClass("d-block mx-auto", Block)
            .AddClass("mud-width-full", Block && FullWidth)
            .AddClass("pa-8", !HasCode)
            .AddClass("px-8 pb-8 pt-2", HasCode)
            .Build();

    protected string SourceClassName =>
        new CssBuilder("docs-section-source")
            .AddClass("outlined", Outlined && ChildContent != null)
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
    private string ActiveSubTab = TabRazor;

    private bool IsVerticalAlign = false;
    private string? CachedCodeKey;
    private string? CachedSubTabKey;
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
                ActiveSubTab = TabRazor;
            }
        }
        else if (Code is not null)
        {
            HasCode = true;
            if (!string.Equals(ActiveCode, Code.Name, StringComparison.Ordinal))
            {
                ActiveCode = Code.Name;
                ActiveSubTab = TabRazor;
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
        if (string.Equals(ActiveCode, value, StringComparison.Ordinal))
        {
            return;
        }

        ActiveCode = value;
        ActiveSubTab = TabRazor;
    }

    public void SetActiveSubTab(string subTab)
    {
        if (string.Equals(ActiveSubTab, subTab, StringComparison.Ordinal))
        {
            return;
        }

        ActiveSubTab = subTab;
    }

    private string GetActiveCode(string value) =>
        string.Equals(value, ActiveCode, StringComparison.Ordinal)
            ? "file-button active"
            : "file-button";

    private string? GetActiveCompanionScriptName()
    {
        if (Codes is null)
        {
            return null;
        }

        foreach (CodeFile codeFile in Codes)
        {
            if (string.Equals(codeFile.Code.Name, ActiveCode, StringComparison.Ordinal))
            {
                return codeFile.ScriptCode?.Name;
            }
        }

        return null;
    }

    private IReadOnlyList<(string Key, string Label)> GetAvailableSubTabs()
    {
        if (string.IsNullOrEmpty(ActiveCode))
        {
            return Array.Empty<(string, string)>();
        }

        IReadOnlyDictionary<string, string> panes = GetParsedPanes(ActiveCode);
        if (panes.Count == 0)
        {
            return Array.Empty<(string, string)>();
        }

        string? companionScript = GetActiveCompanionScriptName();
        List<(string Key, string Label)> tabs = new(OrderedTabDefinitions.Length);

        foreach ((string key, string label) in OrderedTabDefinitions)
        {
            if (string.Equals(key, TabScript, StringComparison.Ordinal))
            {
                if (!string.IsNullOrEmpty(companionScript))
                {
                    tabs.Add((key, label));
                }

                continue;
            }

            if (panes.ContainsKey(key))
            {
                tabs.Add((key, label));
            }
        }

        return tabs;
    }

    private string GetEffectiveSubTab()
    {
        IReadOnlyList<(string Key, string Label)> available = GetAvailableSubTabs();
        if (available.Count == 0)
        {
            return string.Empty;
        }

        foreach ((string key, _) in available)
        {
            if (string.Equals(key, ActiveSubTab, StringComparison.Ordinal))
            {
                return ActiveSubTab;
            }
        }

        return available[0].Key;
    }

    private async Task CopyTextToClipboardAsync()
    {
        string targetCode = Code is null ? ActiveCode : Code.Name;
        string effectiveSubTab = GetEffectiveSubTab();

        if (string.Equals(effectiveSubTab, TabScript, StringComparison.Ordinal))
        {
            string? scriptName = GetActiveCompanionScriptName();
            if (!string.IsNullOrEmpty(scriptName))
            {
                await JsApiService!.CopyToClipboardAsync(HttpUtility.HtmlDecode(Snippets.GetCode(scriptName)));
                return;
            }
        }

        string? tabArg = string.IsNullOrEmpty(effectiveSubTab) ? null : effectiveSubTab;
        await JsApiService!.CopyToClipboardAsync(HttpUtility.HtmlDecode(Snippets.GetCode(targetCode, tabArg)));
    }

    private MarkupString GetCodeMarkup()
    {
        string effectiveSubTab = GetEffectiveSubTab();

        if (string.Equals(CachedCodeKey, ActiveCode, StringComparison.Ordinal) &&
            string.Equals(CachedSubTabKey, effectiveSubTab, StringComparison.Ordinal) &&
            string.Equals(CachedHighLight, HighLight, StringComparison.Ordinal))
        {
            return CachedCodeMarkup;
        }

        string markup = BuildCodeMarkup(ActiveCode, effectiveSubTab);
        CachedCodeKey = ActiveCode;
        CachedSubTabKey = effectiveSubTab;
        CachedHighLight = HighLight;
        CachedCodeMarkup = new MarkupString(markup);

        return CachedCodeMarkup;
    }

    private IReadOnlyDictionary<string, string> GetParsedPanes(string code)
    {
        return ParsedPanesCache.GetOrAdd(code, static codeName =>
        {
            if (!ResourceNameMap.ContainsKey(codeName))
            {
                return FrozenDictionary<string, string>.Empty;
            }

            string raw;
            try
            {
                raw = LoadRawResourceHtml(codeName);
            }
            catch (KeyNotFoundException)
            {
                return FrozenDictionary<string, string>.Empty;
            }

            if (string.IsNullOrEmpty(raw) || !raw.Contains("data-code-tab=", StringComparison.Ordinal))
            {
                return FrozenDictionary<string, string>.Empty;
            }

            Dictionary<string, string> panes = new(StringComparer.Ordinal);
            foreach (Match match in CodePaneRegex().Matches(raw))
            {
                string tabKey = match.Groups["tab"].Value;
                string content = $"<div class=\"mud-codeblock\">\n{match.Groups["body"].Value.Trim()}\n</div>";
                panes[tabKey] = content;
            }

            return panes;
        });
    }

    private static string LoadRawResourceHtml(string code)
    {
        if (!ResourceNameMap.TryGetValue(code, out string? key))
        {
            throw new KeyNotFoundException($"'.{code}Code.html' code not exist");
        }

        return RawHtmlCache.GetOrAdd(code, _ =>
        {
            using Stream? stream = typeof(SectionContent).Assembly.GetManifestResourceStream(key);
            if (stream is null)
            {
                throw new KeyNotFoundException($"'.{code}Code.html' stream not found");
            }

            using StreamReader reader = new(stream);
            return reader.ReadToEnd();
        });
    }

    private string BuildCodeMarkup(string code, string effectiveSubTab)
    {
        try
        {
            string read;

            if (string.Equals(effectiveSubTab, TabScript, StringComparison.Ordinal))
            {
                string? companionScript = GetActiveCompanionScriptName();
                read = !string.IsNullOrEmpty(companionScript)
                    ? LoadRawResourceHtml(companionScript)
                    : LoadRawResourceHtml(code);
            }
            else
            {
                IReadOnlyDictionary<string, string> panes = GetParsedPanes(code);
                read = panes.Count > 0 && panes.TryGetValue(effectiveSubTab, out string? paneHtml)
                    ? paneHtml
                    : LoadRawResourceHtml(code);
            }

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
            Console.Error.WriteLine($"{ex.Message}, {ex.StackTrace}");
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
        if (BreakpointService is not null)
        {
            await SafeJsRuntimeExtensions.TryRunAsync(async () => await BreakpointService.UnsubscribeAsync(this));
        }

        GC.SuppressFinalize(this);
    }

    [GeneratedRegex(@"(?s)<div class=""docs-code-pane"" data-code-tab=""(?<tab>[^""]+)"">\s*(?<body>.*?)\s*</div>\s*(?=<div class=""docs-code-pane""|</div>\s*$)")]
    private static partial Regex CodePaneRegex();
}
