using System.Net;
using System.Text;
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

        [GeneratedRegex(@"^(?<hashes>#{1,4})\s+(?<text>.+)$")]
        private static partial Regex HeadingLineRegex();

        [GeneratedRegex(@"^\s*[-*]\s+(?<item>.+)$")]
        private static partial Regex ListItemLineRegex();

        [GeneratedRegex(@"^\*\*Full Changelog\*\*:\s*(?<url>https://github\.com/CropperBlazor/Cropper\.Blazor/compare/(?<range>[^\s<]+))$")]
        private static partial Regex FullChangelogLineRegex();

        [GeneratedRegex(
            @"`(?<code>[^`]+)`" +
            @"|\[(?<linkText>[^\]]+)\]\((?<linkUrl>https?://[^)\s]+)\)" +
            @"|\((?<parenUrl>https?://[^)\s]+)\)" +
            @"|(?<bareUrl>https?://[^\s<)]+)" +
            @"|\*\*(?<bold>[^*]+)\*\*" +
            @"|(?<![A-Za-z0-9_])@(?<mention>[A-Za-z0-9](?:[A-Za-z0-9-]*[A-Za-z0-9])?)",
            RegexOptions.IgnoreCase)]
        private static partial Regex InlineTokenRegex();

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

        private static bool IsSafeHttpUrl(string? url)
        {
            return !string.IsNullOrWhiteSpace(url)
                && Uri.TryCreate(url, UriKind.Absolute, out Uri? parsed)
                && (parsed.Scheme == Uri.UriSchemeHttps || parsed.Scheme == Uri.UriSchemeHttp);
        }

        private static string GetBody(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            // Encode raw HTML from external GitHub API payloads before applying safe markdown transforms
            string encoded = WebUtility.HtmlEncode(value);
            string[] lines = encoded.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
            StringBuilder builder = new();
            bool inList = false;
            bool inListItem = false;

            foreach (string rawLine in lines)
            {
                AppendMarkdownLine(builder, rawLine.Trim(), ref inList, ref inListItem);
            }

            CloseListIfOpen(builder, ref inList, ref inListItem);

            return builder.ToString();
        }

        private static void AppendMarkdownLine(StringBuilder builder, string line, ref bool inList, ref bool inListItem)
        {
            if (string.IsNullOrEmpty(line))
            {
                CloseListIfOpen(builder, ref inList, ref inListItem);
                return;
            }

            Match changelogMatch = FullChangelogLineRegex().Match(line);
            if (changelogMatch.Success)
            {
                CloseListIfOpen(builder, ref inList, ref inListItem);
                string url = changelogMatch.Groups["url"].Value;
                string range = changelogMatch.Groups["range"].Value;
                builder.Append($"<div class=\"release-changelog-footer\"><span>Full Changelog:</span><a class=\"release-changelog-link\" target=\"_blank\" rel=\"noopener noreferrer\" href=\"{url}\">{range}</a></div>");
                return;
            }

            Match headingMatch = HeadingLineRegex().Match(line);
            if (headingMatch.Success)
            {
                CloseListIfOpen(builder, ref inList, ref inListItem);
                string text = FormatInline(headingMatch.Groups["text"].Value);
                bool isTopHeading = headingMatch.Groups["hashes"].Value.Length <= 2;
                string tag = isTopHeading ? "h3" : "h4";
                string cssClass = isTopHeading ? "release-group-heading" : "release-section-heading";
                builder.Append($"<{tag} class=\"{cssClass}\">{text}</{tag}>");
                return;
            }

            Match listMatch = ListItemLineRegex().Match(line);
            if (listMatch.Success)
            {
                if (!inList)
                {
                    builder.Append("<ul class=\"release-list\">");
                    inList = true;
                }
                else if (inListItem)
                {
                    builder.Append("</li>");
                }

                builder.Append($"<li>{FormatInline(listMatch.Groups["item"].Value)}");
                inListItem = true;
                return;
            }

            if (inListItem)
            {
                builder.Append(' ').Append(FormatInline(line));
                return;
            }

            CloseListIfOpen(builder, ref inList, ref inListItem);
            builder.Append($"<p class=\"release-paragraph\">{FormatInline(line)}</p>");
        }

        private static void CloseListIfOpen(StringBuilder builder, ref bool inList, ref bool inListItem)
        {
            if (inListItem)
            {
                builder.Append("</li>");
                inListItem = false;
            }

            if (inList)
            {
                builder.Append("</ul>");
                inList = false;
            }
        }

        private static string FormatInline(string encodedText)
        {
            return InlineTokenRegex().Replace(encodedText, FormatInlineToken);
        }

        private static string FormatInlineToken(Match match)
        {
            if (match.Groups["code"].Success)
            {
                return $"<code class=\"release-inline-code\">{match.Groups["code"].Value}</code>";
            }

            if (match.Groups["linkUrl"].Success)
            {
                return FormatUrl(match.Groups["linkUrl"].Value, match.Groups["linkText"].Value, wrapInParentheses: false);
            }

            if (match.Groups["parenUrl"].Success)
            {
                return FormatUrl(match.Groups["parenUrl"].Value, customLabel: null, wrapInParentheses: true);
            }

            if (match.Groups["bareUrl"].Success)
            {
                string rawUrl = match.Groups["bareUrl"].Value;
                string trimmedUrl = rawUrl.TrimEnd('.', ',', ';');
                string trailing = rawUrl[trimmedUrl.Length..];
                return FormatUrl(trimmedUrl, customLabel: null, wrapInParentheses: false) + trailing;
            }

            if (match.Groups["bold"].Success)
            {
                return $"<strong>{match.Groups["bold"].Value}</strong>";
            }

            if (match.Groups["mention"].Success)
            {
                string username = match.Groups["mention"].Value;
                return $"<a class=\"release-mention\" target=\"_blank\" rel=\"noopener noreferrer\" href=\"https://github.com/{username}\">@{username}</a>";
            }

            return match.Value;
        }

        private static string FormatUrl(string url, string? customLabel, bool wrapInParentheses)
        {
            if (!IsSafeHttpUrl(url))
            {
                return wrapInParentheses ? $"({url})" : url;
            }

            if (!string.IsNullOrEmpty(customLabel))
            {
                return $"<a class=\"release-link\" target=\"_blank\" rel=\"noopener noreferrer\" href=\"{url}\">{customLabel}</a>";
            }

            Match pullMatch = GitHubPullUrlRegex().Match(url);
            if (pullMatch.Success)
            {
                return $"<a class=\"release-pr-link\" target=\"_blank\" rel=\"noopener noreferrer\" href=\"{url}\">PR #{pullMatch.Groups[3].Value}</a>";
            }

            Match issueMatch = GitHubIssueUrlRegex().Match(url);
            if (issueMatch.Success)
            {
                return $"<a class=\"release-pr-link\" target=\"_blank\" rel=\"noopener noreferrer\" href=\"{url}\">Issue #{issueMatch.Groups[3].Value}</a>";
            }

            string anchor = $"<a class=\"release-link\" target=\"_blank\" rel=\"noopener noreferrer\" href=\"{url}\">{url}</a>";
            return wrapInParentheses ? $"({anchor})" : anchor;
        }
    }
}
