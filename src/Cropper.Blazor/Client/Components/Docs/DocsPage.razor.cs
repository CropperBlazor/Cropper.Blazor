using System.Diagnostics;
using Cropper.Blazor.Client.Models;
using Cropper.Blazor.Client.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Interfaces;

namespace Cropper.Blazor.Client.Components.Docs
{
    public partial class DocsPage : ComponentBase
    {
        private const char NumberSignSymbol = '#';
        private readonly Queue<DocsSectionLink> _bufferedSections = new();
        public MudPageContentNavigation? ContentNavigation { get; set; }
        private Stopwatch Stopwatch = Stopwatch.StartNew();
        private string? Anchor = null;
        private bool IsDisplayView;
        private string? ComponentName;
        [Inject] NavigationManager NavigationManager { get; set; } = null!;
        [Inject] private IRenderQueueService RenderQueue { get; set; } = null!;
        [Parameter] public RenderFragment? ChildContent { get; set; }
        [Parameter] public bool DisplayFooter { get; set; }

        private bool ContentDrawerOpen = true;
        public event Action<Stopwatch>? Rendered;
        private readonly Dictionary<DocsPageSection, MudPageContentSection> _sectionMapper = [];

        private int CurrentSectionCount;

        public int SectionCount => Volatile.Read(ref CurrentSectionCount);

        public int IncrementSectionCount() => Interlocked.Increment(ref CurrentSectionCount) - 1;

        protected override void OnInitialized()
        {
            base.OnInitialized();
            RenderQueue.Clear();
            string relativePath = NavigationManager.ToBaseRelativePath(NavigationManager.Uri);

            int hashIndex = relativePath.IndexOf(NumberSignSymbol);
            if (hashIndex >= 0 && hashIndex + 1 < relativePath.Length)
            {
                Anchor = relativePath[(hashIndex + 1)..];
            }
        }

        protected override void OnParametersSet()
        {
            Stopwatch = Stopwatch.StartNew();
            Volatile.Write(ref CurrentSectionCount, 0);

            /*for after this release is done*/
            IsDisplayView = false;
            ComponentName = "temp";
        }

        protected override void OnAfterRender(bool firstRender)
        {
            if (Stopwatch.IsRunning)
            {
                Stopwatch.Stop();
                Rendered?.Invoke(Stopwatch);
            }

            if (firstRender)
            {
                StateHasChanged();
            }
        }

        public string GetParentTitle(DocsPageSection section)
        {
            if (section?.ParentSection is null ||
                !_sectionMapper.TryGetValue(section.ParentSection, out MudPageContentSection? item))
            {
                return string.Empty;
            }

            return item.Title;
        }

        internal void AddSection(DocsSectionLink sectionLinkInfo, DocsPageSection section)
        {
            InvokeAsync(() => AddSectionAsync(sectionLinkInfo, section));
        }

        private async Task AddSectionAsync(DocsSectionLink sectionLinkInfo, DocsPageSection section)
        {
            _bufferedSections.Enqueue(sectionLinkInfo);

            if (ContentNavigation != null)
            {
                while (_bufferedSections.Count > 0)
                {
                    DocsSectionLink item = _bufferedSections.Dequeue();

                    if (ContentNavigation.Sections.FirstOrDefault(x => x.Id == sectionLinkInfo.Id) == default)
                    {
                        MudPageContentSection? parentInfo = null;

                        if (section.ParentSection is not null)
                        {
                            _sectionMapper.TryGetValue(section.ParentSection, out parentInfo);
                        }

                        MudPageContentSection info =
                            new(sectionLinkInfo.Title, sectionLinkInfo.Id, section.Level,
                                parentInfo);

                        _sectionMapper.Add(section, info);
                        ContentNavigation.AddSection(info, false);
                    }
                }

                ((IMudStateHasChanged)ContentNavigation).StateHasChanged();

                if (Anchor != null)
                {
                    if (sectionLinkInfo.Id == Anchor)
                    {
                        await ContentNavigation.ScrollToSection(new Uri(NavigationManager.Uri));
                        Anchor = null;
                    }
                }
            }
        }
    }
}
