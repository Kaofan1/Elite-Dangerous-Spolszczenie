using System.Text.Json;

namespace EdSpolszczenie;

/// <summary>Installs pack files with a backup and can restore the original English files.</summary>
public static class TranslationInstaller
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static bool HasRecord(GameInstall install) => File.Exists(AppPaths.RecordFile(install));

    public static InstallRecord? ReadRecord(GameInstall install)
    {
        try
        {
            var file = AppPaths.RecordFile(install);
            return File.Exists(file)
                ? JsonSerializer.Deserialize<InstallRecord>(File.ReadAllText(file))
                : null;
        }
        catch
        {
            return null;
        }
    }

    public static string GetStatus(GameInstall install)
    {
        var record = ReadRecord(install);
        if (record is null)
        {
            return "Angielska";
        }

        var missing = record.Files.Any(relative => !File.Exists(Path.Combine(install.RootPath, relative)));
        return missing
            ? "Częściowa – sprawdź pliki"
            : $"Spolszczona ({record.PackName} {record.PackVersion})";
    }

    public static InstallRecord Install(
        GameInstall install,
        string packDir,
        PackManifest manifest,
        Action<string> log)
    {
        ArgumentNullException.ThrowIfNull(install);
        ArgumentNullException.ThrowIfNull(manifest);

        if (HasRecord(install))
        {
            throw new InvalidOperationException(
                "Ta wersja gry ma już zainstalowane spolszczenie. Najpierw przywróć język angielski.");
        }

        if (manifest.Files.Count == 0)
        {
            throw new InvalidOperationException("Paczka nie zawiera plików do instalacji.");
        }

        AppPaths.EnsureDirectories();
        var backupDir = Path.Combine(
            AppPaths.BackupRoot,
            AppPaths.InstallKey(install),
            DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        var backupFiles = Path.Combine(backupDir, "files");
        Directory.CreateDirectory(backupFiles);

        var record = new InstallRecord
        {
            PackName = manifest.Name,
            PackVersion = manifest.Version,
            InstalledAt = DateTime.Now.ToString("O"),
            BackupDir = backupDir,
            ProductPath = install.RootPath
        };

        var copied = new List<string>();
        try
        {
            foreach (var file in manifest.Files)
            {
                var source = TranslationPack.ResolveInside(packDir, file.Source);
                var targetRelative = TranslationPack.NormalizeTarget(file.Target);
                if (source is null || targetRelative is null)
                {
                    throw new InvalidOperationException($"Nieprawidłowa ścieżka pliku: {file.Source} -> {file.Target}");
                }

                var target = Path.GetFullPath(Path.Combine(install.RootPath, targetRelative));
                var targetRoot = Path.GetFullPath(install.RootPath)
                    .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (!target.StartsWith(targetRoot, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Plik docelowy wychodzi poza folder gry: " + file.Target);
                }

                var backup = Path.Combine(backupFiles, targetRelative);
                if (File.Exists(target))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
                    File.Copy(target, backup, true);
                }

                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(source, target, true);
                copied.Add(targetRelative);
                record.Files.Add(targetRelative);
                log($"Skopiowano: {targetRelative}");
            }

            File.WriteAllText(AppPaths.RecordFile(install), JsonSerializer.Serialize(record, JsonOptions));
            return record;
        }
        catch
        {
            // Undo a partial install so the game is never left in a mixed state.
            foreach (var relative in copied)
            {
                try
                {
                    var target = Path.Combine(install.RootPath, relative);
                    var backup = Path.Combine(backupFiles, relative);
                    if (File.Exists(backup))
                    {
                        File.Copy(backup, target, true);
                    }
                    else if (File.Exists(target))
                    {
                        File.Delete(target);
                    }
                }
                catch
                {
                    // Keep the original error.
                }
            }

            try
            {
                if (Directory.Exists(backupDir))
                {
                    Directory.Delete(backupDir, true);
                }
            }
            catch
            {
                // Keep the original error.
            }

            throw;
        }
    }

    /// <summary>Copies the pack files again without touching the backup or the install record.</summary>
    /// <remarks>
    /// The official Elite Dangerous launcher removes unknown files while it checks the game.
    /// The launcher calls this method after that check to put the translation back.
    /// </remarks>
    public static void Refresh(GameInstall install, string packDir, PackManifest manifest)
    {
        foreach (var file in manifest.Files)
        {
            var source = TranslationPack.ResolveInside(packDir, file.Source);
            var targetRelative = TranslationPack.NormalizeTarget(file.Target);
            if (source is null || targetRelative is null || !File.Exists(source))
            {
                continue;
            }

            var target = Path.GetFullPath(Path.Combine(install.RootPath, targetRelative));
            var targetRoot = Path.GetFullPath(install.RootPath)
                .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!target.StartsWith(targetRoot, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(source, target, true);
        }
    }

    public static bool Restore(GameInstall install, Action<string> log)
    {
        var record = ReadRecord(install);
        if (record is null)
        {
            return false;
        }

        foreach (var relative in record.Files)
        {
            var target = Path.Combine(install.RootPath, relative);
            var backup = Path.Combine(record.BackupDir, "files", relative);
            if (File.Exists(backup))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(backup, target, true);
                log($"Przywrócono: {relative}");
            }
            else if (File.Exists(target))
            {
                File.Delete(target);
                log($"Usunięto plik spolszczenia: {relative}");
            }
        }

        File.Delete(AppPaths.RecordFile(install));

        try
        {
            if (Directory.Exists(record.BackupDir))
            {
                Directory.Delete(record.BackupDir, true);
            }
        }
        catch
        {
            log("Uwaga: nie udało się usunąć folderu kopii zapasowej.");
        }

        return true;
    }
}
