using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace PaperClip
{
    internal enum UpdateCheckStatus
    {
        UpToDate,
        UpdateAvailable,
        NetworkError
    }

    internal readonly struct UpdateCheckResult
    {
        public UpdateCheckStatus Status { get; }
        public Version CurrentVersion { get; }
        public Version? LatestVersion { get; }
        public string DownloadUrl { get; }

        public UpdateCheckResult(UpdateCheckStatus status, Version currentVersion, Version? latestVersion, string downloadUrl)
        {
            Status = status;
            CurrentVersion = currentVersion;
            LatestVersion = latestVersion;
            DownloadUrl = downloadUrl;
        }
    }

    internal static class UpdateChecker
    {
        public const string ReleasesPageUrl =
            "https://github.com/FawltyTwr/Clippy/releases/latest";

        public const string LatestReleaseApiUrl =
            "https://api.github.com/repos/FawltyTwr/Clippy/releases/latest";

        private static readonly HttpClient SharedHttpClient = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            HttpClient client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(8)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("PaperClip-Desktop-Assistant/1.0");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return client;
        }

        public static Version GetCurrentVersion()
        {
            Version? raw = Assembly.GetExecutingAssembly().GetName().Version;
            return NormalizeThreePart(raw ?? new Version(1, 0, 0));
        }

        public static async Task<UpdateCheckResult> CheckReleaseAsync()
        {
            Version current = GetCurrentVersion();

            try
            {
                using HttpResponseMessage response = await SharedHttpClient.GetAsync(LatestReleaseApiUrl).ConfigureAwait(false);
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return new UpdateCheckResult(UpdateCheckStatus.UpToDate, current, current, ReleasesPageUrl);
                }

                response.EnsureSuccessStatusCode();
                string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement root = doc.RootElement;

                string downloadUrl = ExtractInstallerDownloadUrl(root);

                if (!root.TryGetProperty("tag_name", out JsonElement tagEl))
                {
                    return new UpdateCheckResult(UpdateCheckStatus.UpToDate, current, current, downloadUrl);
                }

                string? tag = tagEl.GetString()?.Trim();
                if (string.IsNullOrEmpty(tag))
                {
                    return new UpdateCheckResult(UpdateCheckStatus.UpToDate, current, current, downloadUrl);
                }

                if (tag.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                {
                    tag = tag.Substring(1);
                }

                if (Version.TryParse(tag, out Version? parsed))
                {
                    Version remote = NormalizeThreePart(parsed);
                    if (remote > current)
                    {
                        return new UpdateCheckResult(UpdateCheckStatus.UpdateAvailable, current, remote, downloadUrl);
                    }

                    return new UpdateCheckResult(UpdateCheckStatus.UpToDate, current, remote, downloadUrl);
                }

                return new UpdateCheckResult(UpdateCheckStatus.UpToDate, current, current, downloadUrl);
            }
            catch
            {
                return new UpdateCheckResult(UpdateCheckStatus.NetworkError, current, null, ReleasesPageUrl);
            }
        }

        public static void OpenDownloadInBrowser(string? targetUrl = null)
        {
            string candidate = string.IsNullOrWhiteSpace(targetUrl) ? ReleasesPageUrl : targetUrl;
            if (!Uri.TryCreate(candidate, UriKind.Absolute, out Uri? uri) ||
                !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                uri = new Uri(ReleasesPageUrl);
            }

            Process.Start(new ProcessStartInfo(uri.AbsoluteUri)
            {
                UseShellExecute = true
            });
        }

        private static string ExtractInstallerDownloadUrl(JsonElement releaseRoot)
        {
            if (releaseRoot.TryGetProperty("assets", out JsonElement assetsEl) &&
                assetsEl.ValueKind == JsonValueKind.Array)
            {
                string? fallbackMsiUrl = null;
                foreach (JsonElement asset in assetsEl.EnumerateArray())
                {
                    string? name = asset.TryGetProperty("name", out JsonElement n) ? n.GetString() : null;
                    string? url = asset.TryGetProperty("browser_download_url", out JsonElement u) ? u.GetString() : null;
                    if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(url))
                    {
                        continue;
                    }

                    if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        return url;
                    }

                    if (fallbackMsiUrl == null && name.EndsWith(".msi", StringComparison.OrdinalIgnoreCase))
                    {
                        fallbackMsiUrl = url;
                    }
                }

                if (!string.IsNullOrWhiteSpace(fallbackMsiUrl))
                {
                    return fallbackMsiUrl;
                }
            }

            if (releaseRoot.TryGetProperty("html_url", out JsonElement htmlUrlEl))
            {
                string? htmlUrl = htmlUrlEl.GetString();
                if (!string.IsNullOrWhiteSpace(htmlUrl))
                {
                    return htmlUrl;
                }
            }

            return ReleasesPageUrl;
        }

        private static Version NormalizeThreePart(Version v)
        {
            int major = Math.Max(0, v.Major);
            int minor = Math.Max(0, v.Minor);
            int build = Math.Max(0, v.Build);
            return new Version(major, minor, build);
        }
    }
}
