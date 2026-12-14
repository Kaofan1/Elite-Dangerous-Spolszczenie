using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EdSpolszczenie;

public static class AppPaths
{
    public static string DataDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ED-Spolszczenie");

    public static string SettingsFile => Path.Combine(DataDir, "settings.json");
    public static string BackupRoot => Path.Combine(DataDir, "backup");
    public static string RecordDir => Path.Combine(DataDir, "installs");

    public static string InstallKey(GameInstall install) =>
        $"{SafeName(install.ProductFolder)}-{ShortHash(install.RootPath)}";

    public static string RecordFile(GameInstall install) =>
        Path.Combine(RecordDir, InstallKey(install) + ".json");

    public static string SafeName(string value)
    {
        var chars = value.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_').ToArray();
        return new string(chars);
    }

    public static string ShortHash(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value.ToLowerInvariant()));
        return Convert.ToHexString(bytes)[..10].ToLowerInvariant();
    }

    public static void EnsureDirectories()
    {
        Directory.CreateDirectory(DataDir);
        Directory.CreateDirectory(BackupRoot);
        Directory.CreateDirectory(RecordDir);
    }

    public static LauncherSettings LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                return JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(SettingsFile)) ?? new LauncherSettings();
            }
        }
        catch
        {
            // A damaged settings file must not stop the launcher.
        }

        return new LauncherSettings();
    }

    public static void SaveSettings(LauncherSettings settings)
    {
        EnsureDirectories();
        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(SettingsFile, json);
    }
}
