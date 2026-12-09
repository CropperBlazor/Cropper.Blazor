using Cropper.Blazor.Client.Models;

namespace Cropper.Blazor.Client.Services
{
    public class GitHubApiClient(HttpClient http)
    {
        private const string ReleasesEndpoint = "https://api.github.com/repos/CropperBlazor/Cropper.Blazor/releases?per_page=100";
        private GitHubReleases[]? CachedReleases;

        public async Task<GitHubReleases[]> GetReleasesAsync(CancellationToken cancellationToken)
        {
            if (CachedReleases is not null)
            {
                return CachedReleases;
            }

            using HttpRequestMessage request = new(HttpMethod.Get, ReleasesEndpoint);
            request.Headers.Accept.ParseAdd("application/vnd.github+json");

            using HttpResponseMessage response = await http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            GitHubReleases[]? result = await response.Content.ReadFromJsonAsync<GitHubReleases[]>(cancellationToken: cancellationToken);
            CachedReleases = result ?? [];

            return CachedReleases;
        }
    }
}
