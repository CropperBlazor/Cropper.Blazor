using System.Net;
using System.Text.RegularExpressions;
using Cropper.Blazor.Client.Models;
using Cropper.Blazor.Client.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Cropper.Blazor.Client.Pages
{
    public partial class Releases : IDisposable
    {
        [Inject]
        public GitHubApiClient GitHubApiClient { get; set; } = null!;

        [Inject]
        public ISnackbar Snackbar { get; set; } = null!;

        private GitHubReleases[] GitHubReleases = [];
        private CancellationTokenSource? _cancellationTokenSource;
        private bool? HasGitHubReleasesRequestError = null;

        [GeneratedRegex(@"((###\s)(?<subtitle>.+))(?<items>.*(?:\r?\n[*] .*)*)")]
        private static partial Regex SubtitleHeadingRegex();

        [GeneratedRegex(@"((##\s)(?<title>.+))(?<items>.*(?:\r?\n[*] .*)*)")]
        private static partial Regex TitleHeadingRegex();

        [GeneratedRegex(@"-\s*(.*)", RegexOptions.Multiline)]
        private static partial Regex ListItemRegex();

        [GeneratedRegex(@"(@)([A-Za-z0-9-]+),?")]
        private static partial Regex MentionRegex();

        [GeneratedRegex(@"([*][*]Full Changelog[*][*]: )(https://github\.com/CropperBlazor/Cropper\.Blazor/compare/)([^\s<]+)")]
        private static partial Regex FullChangelogRegex();

        [GeneratedRegex(@"\[([^\]]+)\]\((https?://[^)\s]+)\)")]
        private static partial Regex MarkdownLinkRegex();

        [GeneratedRegex(@"\((https?://[^)\s]+)\)", RegexOptions.IgnoreCase)]
        private static partial Regex ParenthesizedUrlRegex();

        [GeneratedRegex(@"^https://github\.com/([^/]+)/([^/]+)/pull/(\d+)$")]
        private static partial Regex GitHubPullUrlRegex();

        [GeneratedRegex(@"^https://github\.com/([^/]+)/([^/]+)/issues/(\d+)$")]
        private static partial Regex GitHubIssueUrlRegex();

        protected override async Task OnInitializedAsync()
        {
            await GetReleasesAsync();
        }

        private async Task GetReleasesAsync()
        {
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = new CancellationTokenSource();

            try
            {
                GitHubReleases = await GitHubApiClient.GetReleasesAsync(_cancellationTokenSource.Token);
                HasGitHubReleasesRequestError = false;
            }
            catch (OperationCanceledException)
            {
                // Component disposed or superseded by a newer request
            }
            catch (Exception ex)
            {
                HasGitHubReleasesRequestError = true;
                Snackbar.Add(ex.Message, Severity.Error);
            }
        }

        public void Dispose()
        {
            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;
            GC.SuppressFinalize(this);
        }

        private static string GetBody(string value)
        {
            // Encode raw HTML from external GitHub API payloads before applying safe markdown link/heading transforms
            string safe = WebUtility.HtmlEncode(value);
            safe = SubtitleHeadingRegex().Replace(safe, "<h6 class=\"mud-typography mud-typography-h6\">${subtitle}</h6><ul class=\"mt-3 mb-6 px-6\">${items}</ul>");
            safe = TitleHeadingRegex().Replace(safe, "<h5 class=\"mud-typography mud-typography-h5\">${title}</h5><ul class=\"mt-3 mb-6 px-6\">${items}</ul>");
            safe = ListItemRegex().Replace(safe, "<li>$1</li>");
            safe = MentionRegex().Replace(safe, m => $"<a target=\"_blank\" rel=\"noopener noreferrer\" href=\"https://github.com/{m.Groups[2].Value}\" class=\"mud-link mud-default-text mud-link-underline-hover\"><b>@{m.Groups[2].Value}</b></a>");
            safe = FullChangelogRegex().Replace(safe, "<p class=\"mud-typography mud-typography-body1\">Full Changelog: <a rel=\"noopener noreferrer\" style=\"color: var(--mud-palette-primary);\" target=\"_blank\" href=\"$2$3\" class=\"docs-code docs-code-primary\">$3</a></p>");
            safe = MarkdownLinkRegex().Replace(safe, "<a class=\"text-with-dots\" target=\"_blank\" rel=\"noopener noreferrer\" style=\"color: var(--mud-palette-primary);\" href=\"$2\">$1</a>");
            safe = ParenthesizedUrlRegex().Replace(safe, ReplaceLinkUrl);

            return safe;
        }

        private static string ReplaceLinkUrl(Match match)
        {
            string url = match.Groups[1].Value;

            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? result)
                || (result.Scheme != Uri.UriSchemeHttps && result.Scheme != Uri.UriSchemeHttp))
            {
                return match.Value;
            }

            Match pullMatch = GitHubPullUrlRegex().Match(url);
            if (pullMatch.Success)
            {
                return $"<a target=\"_blank\" rel=\"noopener noreferrer\" style=\"color: var(--mud-palette-primary);\" href=\"{url}\">PR#{pullMatch.Groups[3].Value}</a>";
            }

            Match issueMatch = GitHubIssueUrlRegex().Match(url);
            if (issueMatch.Success)
            {
                return $"<a target=\"_blank\" rel=\"noopener noreferrer\" style=\"color: var(--mud-palette-primary);\" href=\"{url}\">Issue#{issueMatch.Groups[3].Value}</a>";
            }

            return $"(<a target=\"_blank\" class=\"text-with-dots\" rel=\"noopener noreferrer\" style=\"color: var(--mud-palette-primary);\" href=\"{result}\">{result}</a>)";
        }
    }
}
