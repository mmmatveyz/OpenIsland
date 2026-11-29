using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace DynamicIsland.Services;

/// <summary>
/// Updates from the project's GitHub releases. Checks the latest release, compares versions,
/// downloads the installer (only from GitHub, verified against the SHA-256 digest GitHub publishes)
/// and runs it silently; the installer closes the island, updates it in place and starts it again.
/// A portable copy (no installer next to it) just opens the release page.
/// </summary>
public static class Updater
{
    public const string Repo = "mmmatveyz/OpenIsland";
    public static string ReleasesPage => $"https://github.com/{Repo}/releases/latest";

    public sealed record UpdateInfo(Version Version, string Tag, string? SetupUrl, long SetupSize, string? Sha256, string PageUrl, string Notes = "");

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("OpenIsland-Updater");   // GitHub requires a user agent; nothing personal in it
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return http;
    }

    public static Version Current
    {
        get
        {
            // OPENISLAND_FAKE_VERSION=1.0.0 pretends to be an older build (for testing the updater)
            if (Version.TryParse(Environment.GetEnvironmentVariable("OPENISLAND_FAKE_VERSION"), out var fake)) return fake;
            var v = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0);
            return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
        }
    }

    /// <summary>True when this copy was installed with the setup (so it can update itself).</summary>
    public static bool CanSelfUpdate => Uninstaller.InstalledUninstaller != null && !Uninstaller.IsDevBuild;

    /// <summary>The newer release, or null when this is the latest.</summary>
    public static async Task<UpdateInfo?> CheckAsync(CancellationToken ct = default)
    {
        return Parse(await Http.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest", ct), Current);
    }

    /// <summary>GitHub's answer about the latest release: the update, or null when it is not newer than <paramref name="current"/>.</summary>
    internal static UpdateInfo? Parse(string json, Version current)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var tag = root.GetProperty("tag_name").GetString() ?? "";
        if (!Version.TryParse(tag.TrimStart('v', 'V'), out var latest)) return null;
        latest = new Version(latest.Major, latest.Minor, Math.Max(0, latest.Build));
        if (latest <= current) return null;

        string? url = null, sha = null;
        long size = 0;
        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            var name = asset.GetProperty("name").GetString() ?? "";
            if (!name.EndsWith("-setup.exe", StringComparison.OrdinalIgnoreCase) &&
                !(name.StartsWith("OpenIslandSetup-", StringComparison.OrdinalIgnoreCase) && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)))
                continue;
            url = asset.GetProperty("browser_download_url").GetString();
            size = asset.GetProperty("size").GetInt64();
            if (asset.TryGetProperty("digest", out var d) && d.GetString() is string digest && digest.StartsWith("sha256:"))
                sha = digest["sha256:".Length..];
            break;
        }
        var page = root.TryGetProperty("html_url", out var h) ? h.GetString() ?? ReleasesPage : ReleasesPage;
        var notes = root.TryGetProperty("body", out var b) && b.ValueKind == JsonValueKind.String ? b.GetString() ?? "" : "";
        return new UpdateInfo(latest, tag, url, size, sha, page, notes);
    }

    /// <summary>Extracts concise summary bullets from GitHub release Markdown body in the user's preferred language.</summary>
    public static List<string> ParseReleaseNotes(string? markdown, bool preferRussian)
    {
        if (string.IsNullOrWhiteSpace(markdown)) return [];

        var lines = markdown.Replace("\r", "").Split('\n');
        var all = new List<(string Section, string Text)>();
        string section = "";
        bool hasRu = false, hasEn = false;

        foreach (var raw in lines)
        {
            var trimmed = raw.Trim();
            if (trimmed.StartsWith("### ") || trimmed.StartsWith("## "))
            {
                var heading = trimmed.TrimStart('#', ' ');
                if (heading.Contains("по-русски", StringComparison.OrdinalIgnoreCase)
                    || heading.Contains("что нового", StringComparison.OrdinalIgnoreCase))
                {
                    section = "ru";
                    hasRu = true;
                }
                else if (heading.Contains("what's new", StringComparison.OrdinalIgnoreCase)
                         || heading.Contains("english", StringComparison.OrdinalIgnoreCase))
                {
                    section = "en";
                    hasEn = true;
                }
                else if (heading.Contains("скачать", StringComparison.OrdinalIgnoreCase)
                         || heading.Contains("download", StringComparison.OrdinalIgnoreCase))
                {
                    section = "skip";
                }
                else
                {
                    section = "";
                }
                continue;
            }

            if (section == "skip") continue;
            if (!trimmed.StartsWith("- ") && !trimmed.StartsWith("* ")) continue;

            var text = trimmed[2..].Replace("**", "").Replace("`", "").Trim();
            if (text.Length == 0) continue;

            int colon = text.IndexOf(": ", StringComparison.Ordinal);
            int stop = text.IndexOf(". ", Math.Max(0, colon), StringComparison.Ordinal);
            if (stop > 0 && text.Length > 150) text = text[..(stop + 1)];
            all.Add((section, text));
        }

        string? want = hasRu && hasEn ? (preferRussian ? "ru" : "en")
                     : hasRu && preferRussian ? "ru"
                     : hasEn && !preferRussian ? "en"
                     : null;

        var result = new List<string>();
        foreach (var (sec, text) in all)
        {
            if (want != null && sec != want) continue;
            result.Add(text);
        }
        return result;
    }

    /// <summary>Download the installer to a temp file and verify it. Reports 0..1.</summary>
    public static async Task<string> DownloadAsync(UpdateInfo info, IProgress<double>? progress, CancellationToken ct = default)
    {
        if (info.SetupUrl == null || !Uri.TryCreate(info.SetupUrl, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || !uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("No installer in this release");

        // no published digest = nothing to check the file against: never run an installer we can't verify
        if (string.IsNullOrWhiteSpace(info.Sha256) || info.Sha256.Length != 64)
            throw new InvalidOperationException("This release has no checksum to verify the installer with");

        var path = Path.Combine(Path.GetTempPath(), $"OpenIslandSetup-{info.Version}.exe");
        using (var resp = await Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            resp.EnsureSuccessStatusCode();
            long total = resp.Content.Headers.ContentLength ?? info.SetupSize;
            await using var src = await resp.Content.ReadAsStreamAsync(ct);
            await using var dst = File.Create(path);
            var buf = new byte[81920];
            long done = 0;
            int n;
            while ((n = await src.ReadAsync(buf, ct)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n), ct);
                done += n;
                if (total > 0) progress?.Report((double)done / total);
            }
        }

        // the file must be exactly what GitHub says it published
        {
            await using var f = File.OpenRead(path);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(f, ct));
            if (!hash.Equals(info.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(path);
                throw new InvalidOperationException("The downloaded installer failed the integrity check");
            }
        }
        return path;
    }

    /// <summary>Run the installer quietly; it closes this app, updates it and starts it again.</summary>
    public static void Install(string setupPath) =>
        Process.Start(new ProcessStartInfo(setupPath, "/SILENT /SUPPRESSMSGBOXES /NORESTART /RELAUNCH=1") { UseShellExecute = true });
}
