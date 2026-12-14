using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace EdSpolszczenie;

/// <summary>Finds every installed Elite Dangerous product, including Legacy, Horizons and Odyssey.</summary>
public static class GameLocator
{
    public static List<GameInstall> FindAll(IEnumerable<string> extraRoots)
    {
        var roots = new List<string>();
        roots.AddRange(FindSteamRoots());
        roots.AddRange(FindEpicRoots());

        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        roots.Add(Path.Combine(local, "Frontier_Developments", "Products"));
        roots.Add(Path.Combine(local, "Frontier_Developments"));
        roots.Add(Path.Combine(programFilesX86, "Frontier", "Products"));
        roots.Add(Path.Combine(programFilesX86, "Frontier"));
        roots.Add(Path.Combine(programFiles, "Frontier", "Products"));
        roots.Add(Path.Combine(programFiles, "Frontier"));
        roots.AddRange(extraRoots);

        var results = new Dictionary<string, GameInstall>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in roots)
        {
            foreach (var install in Scan(root))
            {
                results[install.RootPath] = install;
            }
        }

        return results.Values
            .OrderBy(i => i.DisplayName, StringComparer.CurrentCulture)
            .ThenBy(i => i.RootPath, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static IEnumerable<GameInstall> Scan(string root)
    {
        if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
        {
            yield break;
        }

        // The folder itself can be a product folder.
        if (File.Exists(Path.Combine(root, "EliteDangerous64.exe")))
        {
            yield return Create(root, false);
            yield break;
        }

        // The folder can be the game root or the Products folder.
        var products = Directory.Exists(Path.Combine(root, "Products"))
            ? Path.Combine(root, "Products")
            : root;

        foreach (var dir in SafeEnumerateDirectories(products))
        {
            if (File.Exists(Path.Combine(dir, "EliteDangerous64.exe")))
            {
                yield return Create(dir, root.Contains("steamapps", StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    private static GameInstall Create(string productDir, bool isSteam)
    {
        var folder = Path.GetFileName(productDir.TrimEnd(Path.DirectorySeparatorChar));
        return new GameInstall(folder, productDir, DisplayName(folder), FindLauncher(productDir), isSteam);
    }

    private static string DisplayName(string folder) => folder switch
    {
        "elite-dangerous-odyssey-64" => "Elite Dangerous: Odyssey",
        "elite-dangerous-64" => "Elite Dangerous (Legacy)",
        "elite-dangerous-horizons-64" => "Elite Dangerous: Horizons",
        _ => "Elite Dangerous: " + folder
    };

    private static string? FindLauncher(string productDir)
    {
        var dir = new DirectoryInfo(productDir);
        for (var i = 0; i < 3 && dir is not null; i++, dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "EDLaunch.exe");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static IEnumerable<string> FindSteamRoots()
    {
        var steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
        if (string.IsNullOrWhiteSpace(steam))
        {
            steam = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
        }

        if (!Directory.Exists(steam))
        {
            yield break;
        }

        yield return Path.Combine(steam, "steamapps", "common", "Elite Dangerous");

        var librariesFile = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(librariesFile))
        {
            yield break;
        }

        string text;
        try
        {
            text = File.ReadAllText(librariesFile);
        }
        catch
        {
            yield break;
        }

        foreach (Match match in Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\""))
        {
            var library = match.Groups[1].Value.Replace(@"\\", @"\");
            yield return Path.Combine(library, "steamapps", "common", "Elite Dangerous");
        }
    }

    private static IEnumerable<string> FindEpicRoots()
    {
        var manifests = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Epic", "EpicGamesLauncher", "Data", "Manifests");

        if (!Directory.Exists(manifests))
        {
            yield break;
        }

        foreach (var file in SafeEnumerateFiles(manifests, "*.item"))
        {
            string? location = null;
            string? name = null;
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(file));
                var root = doc.RootElement;
                if (root.TryGetProperty("DisplayName", out var nameElement))
                {
                    name = nameElement.GetString();
                }

                if (root.TryGetProperty("InstallLocation", out var locationElement))
                {
                    location = locationElement.GetString();
                }
            }
            catch
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(location) &&
                name is not null &&
                name.Contains("Elite Dangerous", StringComparison.OrdinalIgnoreCase))
            {
                yield return location;
            }
        }
    }

    private static IEnumerable<string> SafeEnumerateDirectories(string path)
    {
        try
        {
            return Directory.EnumerateDirectories(path);
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    private static IEnumerable<string> SafeEnumerateFiles(string path, string pattern)
    {
        try
        {
            return Directory.EnumerateFiles(path, pattern);
        }
        catch
        {
            return Array.Empty<string>();
        }
    }
}
