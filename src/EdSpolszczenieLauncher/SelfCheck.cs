using System.Text.Json;

namespace EdSpolszczenie;

/// <summary>Console check of the core logic. Run with: ED-Spolszczenie-Launcher.exe --check</summary>
internal static class SelfCheck
{
    public static int Run()
    {
        var failures = 0;
        var temp = Path.Combine(Path.GetTempPath(), "ed-pl-check-" + Guid.NewGuid().ToString("N"));

        try
        {
            var gameRoot = Path.Combine(temp, "game");
            var product = Path.Combine(gameRoot, "Products", "elite-dangerous-odyssey-64");
            Directory.CreateDirectory(product);
            File.WriteAllText(Path.Combine(product, "EliteDangerous64.exe"), "");
            File.WriteAllText(Path.Combine(product, "ed_loc_patch.json"), "ENGLISH");

            var found = GameLocator.Scan(gameRoot).ToList();
            Check(ref failures, "wykrywanie wersji gry",
                found.Count == 1 &&
                found[0].ProductFolder == "elite-dangerous-odyssey-64" &&
                found[0].DisplayName == "Elite Dangerous: Odyssey");

            var packDir = Path.Combine(temp, "pack");
            Directory.CreateDirectory(Path.Combine(packDir, "pl"));
            File.WriteAllText(Path.Combine(packDir, "pl", "ed_loc_patch.json"), "POLSKI");
            File.WriteAllText(Path.Combine(packDir, "pl", "strings.json"), JsonSerializer.Serialize(new[]
            {
                new TranslationEntry { Key = "ui.play", English = "Play", Polish = "Graj", Reviewed = true },
                new TranslationEntry { Key = "ui.cargo", English = "{0} tonnes of cargo", Polish = "{0} ton ładunku", Reviewed = true }
            }));
            File.WriteAllText(Path.Combine(packDir, "manifest.json"), JsonSerializer.Serialize(new PackManifest
            {
                Name = "Test",
                Version = "1.0",
                StringsFile = "pl/strings.json",
                Files = new List<PackFile>
                {
                    new() { Source = "pl/ed_loc_patch.json", Target = "ed_loc_patch.json" }
                }
            }));

            var report = new ValidationReport();
            var manifest = TranslationPack.Load(packDir, report);
            Check(ref failures, "poprawna paczka bez błędów",
                manifest is not null && !report.HasErrors && report.EntryCount == 2 && report.ReviewedCount == 2);

            if (manifest is not null && found.Count == 1)
            {
                var install = found[0];
                TranslationInstaller.Install(install, packDir, manifest, _ => { });
                Check(ref failures, "instalacja podmienia plik",
                    File.ReadAllText(Path.Combine(product, "ed_loc_patch.json")) == "POLSKI");
                Check(ref failures, "powstał zapis instalacji", TranslationInstaller.HasRecord(install));

                var restored = TranslationInstaller.Restore(install, _ => { });
                Check(ref failures, "przywracanie angielskiego",
                    restored &&
                    File.ReadAllText(Path.Combine(product, "ed_loc_patch.json")) == "ENGLISH" &&
                    !TranslationInstaller.HasRecord(install));
            }

            var badDir = Path.Combine(temp, "bad");
            Directory.CreateDirectory(Path.Combine(badDir, "pl"));
            File.WriteAllText(Path.Combine(badDir, "pl", "x.json"), "x");
            File.WriteAllText(Path.Combine(badDir, "pl", "strings.json"), JsonSerializer.Serialize(new[]
            {
                new TranslationEntry { Key = "a", English = "{0} items", Polish = "przedmioty", Reviewed = true },
                new TranslationEntry { Key = "b", English = "Back", Polish = "", Reviewed = false },
                new TranslationEntry { Key = "a", English = "Stop", Polish = "Stop", Reviewed = true }
            }));
            File.WriteAllText(Path.Combine(badDir, "manifest.json"), JsonSerializer.Serialize(new PackManifest
            {
                Name = "Zła paczka",
                Version = "1.0",
                StringsFile = "pl/strings.json",
                Files = new List<PackFile>
                {
                    new() { Source = "pl/x.json", Target = "../evil.txt" }
                }
            }));

            var badReport = new ValidationReport();
            TranslationPack.Load(badDir, badReport);
            Check(ref failures, "blokowanie błędnej paczki", badReport.HasErrors);

            var exeReport = new ValidationReport();
            var exeDir = Path.Combine(temp, "exe-pack");
            Directory.CreateDirectory(Path.Combine(exeDir, "pl"));
            File.WriteAllText(Path.Combine(exeDir, "pl", "x.dll"), "x");
            File.WriteAllText(Path.Combine(exeDir, "manifest.json"), JsonSerializer.Serialize(new PackManifest
            {
                Name = "EXE",
                Version = "1.0",
                Files = new List<PackFile>
                {
                    new() { Source = "pl/x.dll", Target = "EliteDangerous64.exe" }
                }
            }));
            TranslationPack.Load(exeDir, exeReport);
            Check(ref failures, "blokowanie podmiany EXE", exeReport.HasErrors);
        }
        finally
        {
            try
            {
                if (Directory.Exists(temp))
                {
                    Directory.Delete(temp, true);
                }
            }
            catch
            {
                // Leave the temporary folder if a file is still locked.
            }
        }

        Console.WriteLine(failures == 0 ? "SELF-CHECK: PASS" : $"SELF-CHECK: FAIL ({failures})");
        Console.Out.Flush();
        return failures == 0 ? 0 : 1;
    }

    private static void Check(ref int failures, string name, bool condition)
    {
        Console.WriteLine((condition ? "PASS: " : "FAIL: ") + name);
        if (!condition)
        {
            failures++;
        }
    }
}
