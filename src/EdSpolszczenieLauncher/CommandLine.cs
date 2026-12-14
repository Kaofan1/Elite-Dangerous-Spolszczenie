using System.Text;

namespace EdSpolszczenie;

internal static class CommandLine
{
    public static void PrepareConsole()
    {
        try
        {
            Console.OutputEncoding = Encoding.UTF8;
        }
        catch
        {
            // The console may not support UTF-8.
        }
    }

    public static int Validate(string packDir)
    {
        var report = new ValidationReport();
        var manifest = TranslationPack.Load(packDir, report);

        Console.WriteLine(manifest is null
            ? "PACK: invalid"
            : $"PACK: {manifest.Name} {manifest.Version} | entries: {report.EntryCount} | files: {manifest.Files.Count}");

        foreach (var issue in report.Issues.OrderByDescending(i => i.Severity))
        {
            var key = string.IsNullOrWhiteSpace(issue.Key) ? "" : $" [{issue.Key}]";
            Console.WriteLine($"{issue.Severity.ToString().ToUpperInvariant()}{key}: {issue.Message}");
        }

        Console.WriteLine(report.HasErrors || manifest is null ? "VALIDATION: FAIL" : "VALIDATION: PASS");
        return report.HasErrors || manifest is null ? 1 : 0;
    }

    public static int InstallPack(string packDir, string gameDir)
    {
        var report = new ValidationReport();
        var manifest = TranslationPack.Load(packDir, report);
        if (manifest is null || report.HasErrors)
        {
            Console.WriteLine("VALIDATION: FAIL");
            foreach (var issue in report.Issues.Where(i => i.Severity == IssueSeverity.Error))
            {
                Console.WriteLine("ERROR: " + issue.Message);
            }

            return 1;
        }

        if (!Directory.Exists(gameDir))
        {
            Console.WriteLine("GAME: folder not found: " + gameDir);
            return 1;
        }

        var product = Path.GetFileName(Path.TrimEndingDirectorySeparator(gameDir));
        var install = new GameInstall(product, gameDir, product, null, false);
        if (TranslationInstaller.HasRecord(install))
        {
            Console.WriteLine("GAME: a translation is already installed. Restore it first.");
            return 1;
        }

        var record = TranslationInstaller.Install(install, packDir, manifest, Console.WriteLine);
        Console.WriteLine("INSTALLED: " + record.BackupDir);
        return 0;
    }

    public static int Restore(string gameDir)
    {
        if (!Directory.Exists(gameDir))
        {
            Console.WriteLine("GAME: folder not found: " + gameDir);
            return 1;
        }

        var product = Path.GetFileName(Path.TrimEndingDirectorySeparator(gameDir));
        var install = new GameInstall(product, gameDir, product, null, false);
        var restored = TranslationInstaller.Restore(install, Console.WriteLine);
        Console.WriteLine(restored ? "RESTORED" : "GAME: no translation record");
        return restored ? 0 : 1;
    }
}
