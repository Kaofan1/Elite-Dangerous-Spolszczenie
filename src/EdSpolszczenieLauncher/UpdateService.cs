using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;

namespace EdSpolszczenie;

public sealed record UpdateInfo(string Version, string Title, string DownloadUrl, string PageUrl, string Notes);

/// <summary>Checks GitHub Releases and swaps the launcher EXE after a download.</summary>
public static class UpdateService
{
    public const string RepositoryUrl = "https://github.com/Kaofan1/Elite-Dangerous-Spolszczenie";
    private const string LatestReleaseUrl =
        "https://api.github.com/repos/Kaofan1/Elite-Dangerous-Spolszczenie/releases/latest";

    public static string CurrentVersion =>
        Assembly.GetExecutingAssembly().GetName().Version is { } version
            ? version.ToString(3)
            : "1.0.0";

    public static async Task<UpdateInfo?> CheckAsync(CancellationToken cancellationToken)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("ED-Spolszczenie-Launcher/" + CurrentVersion);
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

        using var response = await client.GetAsync(LatestReleaseUrl, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var release = await response.Content.ReadFromJsonAsync<Release>(
            cancellationToken: cancellationToken);
        if (release is null || string.IsNullOrWhiteSpace(release.TagName))
        {
            return null;
        }

        var versionText = release.TagName.TrimStart('v', 'V');
        if (!Version.TryParse(versionText, out var latest) ||
            !Version.TryParse(CurrentVersion, out var current) ||
            latest <= current)
        {
            return null;
        }

        var asset = release.Assets.FirstOrDefault(a =>
            a.Name.EndsWith("ED-Spolszczenie-Launcher.exe", StringComparison.OrdinalIgnoreCase));
        if (asset is null || string.IsNullOrWhiteSpace(asset.DownloadUrl))
        {
            return null;
        }

        return new UpdateInfo(
            versionText,
            release.Name ?? "Aktualizacja",
            asset.DownloadUrl,
            release.HtmlUrl,
            release.Body ?? "");
    }

    public static async Task DownloadAndRestartAsync(UpdateInfo update, CancellationToken cancellationToken)
    {
        var target = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(target) || !File.Exists(target))
        {
            throw new InvalidOperationException("Nie można ustalić ścieżki launchera.");
        }

        var tempDir = Path.Combine(Path.GetTempPath(), "ED-Spolszczenie-Update");
        Directory.CreateDirectory(tempDir);
        var download = Path.Combine(tempDir, "ED-Spolszczenie-Launcher.exe");
        var script = Path.Combine(tempDir, "update.cmd");

        using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(2) })
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd("ED-Spolszczenie-Launcher/" + CurrentVersion);
            await using var source = await client.GetStreamAsync(update.DownloadUrl, cancellationToken);
            await using var file = File.Create(download);
            await source.CopyToAsync(file, cancellationToken);
        }

        if (new FileInfo(download).Length < 1_000_000)
        {
            throw new InvalidOperationException("Pobrany plik jest za mały. Aktualizacja przerwana.");
        }

        var command = new StringBuilder()
            .AppendLine("@echo off")
            .AppendLine("timeout /t 2 /nobreak >nul")
            .AppendLine($"copy /y \"{download}\" \"{target}\" >nul")
            .AppendLine($"start \"\" \"{target}\"")
            .AppendLine("del \"%~f0\"")
            .ToString();

        await File.WriteAllTextAsync(script, command, Encoding.ASCII, cancellationToken);

        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = "/c \"" + script + "\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        });
    }

    private sealed class Release
    {
        [JsonPropertyName("tag_name")]
        public string TagName { get; set; } = "";

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("html_url")]
        public string HtmlUrl { get; set; } = "";

        [JsonPropertyName("body")]
        public string? Body { get; set; }

        [JsonPropertyName("assets")]
        public List<Asset> Assets { get; set; } = new();
    }

    private sealed class Asset
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("browser_download_url")]
        public string DownloadUrl { get; set; } = "";
    }
}
