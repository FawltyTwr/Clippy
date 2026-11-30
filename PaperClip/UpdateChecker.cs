using System;
using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace PaperClip
{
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

        public static async Task<Version?> CheckForNewerVersionAsync()
        {
            try
            {
                string json = await SharedHttpClient.GetStringAsync(LatestReleaseApiUrl).ConfigureAwait(false);
                using JsonDocument doc = JsonDocument.Parse(json);
                if (!doc.RootElement.TryGetProperty("tag_name", out JsonElement tagEl))
                {
                    return null;
                }

                string? tag = tagEl.GetString()?.Trim();
                if (string.IsNullOrEmpty(tag))
                {
                    return null;
                }

                if (tag.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                {
                    tag = tag.Substring(1);
                }

                if (Version.TryParse(tag, out Version? parsed))
                {
                    Version remote = NormalizeThreePart(parsed);
                    Version current = GetCurrentVersion();
                    if (remote > current)
                    {
                        return remote;
                    }
                }
            }
            catch
            {
                // Offline, rate-limited, or no public release published yet — stay quiet and retry later.
            }

            return null;
        }

        public static void OpenInstallerInBrowser()
        {
            Process.Start(new ProcessStartInfo(ReleasesPageUrl)
            {
                UseShellExecute = true
            });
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
