using System.Text.Json;
using System.Text.RegularExpressions;

namespace EdSpolszczenie;

/// <summary>Loads and checks a translation pack before anything is copied into the game.</summary>
public static class TranslationPack
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };

    private static readonly Regex PlaceholderRegex = new(@"\{[^{}]*\}", RegexOptions.Compiled);
    private static readonly Regex SymbolRegex = new(@"\$[A-Za-z0-9_]+;", RegexOptions.Compiled);

    public static PackManifest? Load(string packDir, ValidationReport report)
    {
        if (string.IsNullOrWhiteSpace(packDir) || !Directory.Exists(packDir))
        {
            report.Error("Nie znaleziono folderu paczki: " + packDir);
            return null;
        }

        var manifestPath = Path.Combine(packDir, "manifest.json");
        if (!File.Exists(manifestPath))
        {
            report.Error("Brak pliku manifest.json w folderze paczki.");
            return null;
        }

        PackManifest? manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<PackManifest>(File.ReadAllText(manifestPath), JsonOptions);
        }
        catch (Exception ex)
        {
            report.Error("manifest.json ma błędny format: " + ex.Message);
            return null;
        }

        if (manifest is null)
        {
            report.Error("manifest.json jest pusty.");
            return null;
        }

        if (string.IsNullOrWhiteSpace(manifest.Name))
        {
            report.Error("W manifeście brakuje nazwy paczki (name).");
        }

        if (string.IsNullOrWhiteSpace(manifest.Version))
        {
            report.Error("W manifeście brakuje wersji paczki (version).");
        }

        if (manifest.Files.Count == 0)
        {
            report.Error("Paczka nie zawiera plików do instalacji w grze (files).");
        }

        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in manifest.Files)
        {
            if (string.IsNullOrWhiteSpace(file.Source) || string.IsNullOrWhiteSpace(file.Target))
            {
                report.Error("Każdy plik paczki musi mieć pole source i target.");
                continue;
            }

            var source = ResolveInside(packDir, file.Source);
            if (source is null || !File.Exists(source))
            {
                report.Error($"Brak pliku źródłowego w paczce: {file.Source}");
            }

            var target = NormalizeTarget(file.Target);
            if (target is null)
            {
                report.Error($"Niebezpieczna ścieżka docelowa: {file.Target}");
                continue;
            }

            if (target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                report.Error($"Paczka nie może podmieniać plików EXE: {file.Target}");
                continue;
            }

            if (!targets.Add(target))
            {
                report.Error($"Ten sam plik docelowy występuje więcej niż raz: {file.Target}");
            }
        }

        if (!string.IsNullOrWhiteSpace(manifest.StringsFile))
        {
            LoadStrings(packDir, manifest.StringsFile, report);
        }
        else
        {
            report.Warning("Paczka nie ma pliku tekstów (stringsFile). Nie można sprawdzić jakości tłumaczenia.");
        }

        return manifest;
    }

    private static void LoadStrings(string packDir, string stringsFile, ValidationReport report)
    {
        var path = ResolveInside(packDir, stringsFile);
        if (path is null || !File.Exists(path))
        {
            report.Error("Brak pliku tekstów: " + stringsFile);
            return;
        }

        List<TranslationEntry>? entries;
        try
        {
            entries = JsonSerializer.Deserialize<List<TranslationEntry>>(File.ReadAllText(path), JsonOptions);
        }
        catch (Exception ex)
        {
            report.Error("Plik tekstów ma błędny format: " + ex.Message);
            return;
        }

        if (entries is null)
        {
            report.Error("Plik tekstów jest pusty.");
            return;
        }

        report.EntryCount = entries.Count;
        if (entries.Count == 0)
        {
            report.Warning("Plik tekstów nie zawiera żadnych pozycji.");
            return;
        }

        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in entries)
        {
            var label = string.IsNullOrWhiteSpace(entry.Key) ? "(bez klucza)" : entry.Key;

            if (string.IsNullOrWhiteSpace(entry.Key))
            {
                report.Error("Pozycja bez klucza (key).", label);
            }
            else if (!keys.Add(entry.Key))
            {
                report.Error("Zduplikowany klucz w pliku tekstów.", entry.Key);
            }

            if (string.IsNullOrWhiteSpace(entry.Polish))
            {
                report.Error("Puste tłumaczenie polskie.", label);
                continue;
            }

            if (string.IsNullOrWhiteSpace(entry.Key))
            {
                continue;
            }

            if (entry.Reviewed)
            {
                report.ReviewedCount++;
            }
            else
            {
                report.Error("Tłumaczenie niezatwierdzone przez człowieka (reviewed = false).", label);
            }

            if (entry.Polish.Any(c => c < 0x20 && c is not '\n' and not '\r' and not '\t'))
            {
                report.Error("Tłumaczenie zawiera niedozwolone znaki sterujące.", label);
            }

            CompareTokens(label, entry.English, entry.Polish, report);
            CompareLineBreaks(label, entry.English, entry.Polish, report);

            if (!string.IsNullOrWhiteSpace(entry.English) &&
                !string.Equals(entry.Note, "nazwa własna", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(entry.English.Trim(), entry.Polish.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                report.Warning("Polski tekst jest taki sam jak angielski. Sprawdź, czy to nazwa własna.", label);
            }

            if (entry.Polish.Length > 500 && entry.Polish.Length > entry.English.Length * 1.3)
            {
                report.Warning(
                    $"Polski tekst jest znacznie dłuższy od angielskiego ({entry.Polish.Length} znaków, angielski ma {entry.English.Length}) i może zostać obcięty w grze.",
                    label);
            }
        }
    }

    private static void CompareTokens(string key, string english, string polish, ValidationReport report)
    {
        var englishPlaceholders = PlaceholderRegex.Matches(english).Select(m => m.Value);
        var polishPlaceholders = PlaceholderRegex.Matches(polish).Select(m => m.Value);
        if (!SameItems(englishPlaceholders, polishPlaceholders))
        {
            report.Error("Inne znaczniki {0}, {1} itd. niż w tekście angielskim.", key);
        }

        var englishSymbols = SymbolRegex.Matches(english).Select(m => m.Value);
        var polishSymbols = SymbolRegex.Matches(polish).Select(m => m.Value);
        if (!SameItems(englishSymbols, polishSymbols))
        {
            report.Error("Inne symbole $nazwa; niż w tekście angielskim.", key);
        }
    }

    private static void CompareLineBreaks(string key, string english, string polish, ValidationReport report)
    {
        static int Count(string text) =>
            Regex.Matches(text, @"\\n").Count + text.Count(c => c == '\n');

        if (Count(english) != Count(polish))
        {
            report.Error("Inna liczba przejść do nowej linii (\\n) niż w tekście angielskim.", key);
        }
    }

    private static bool SameItems(IEnumerable<string> left, IEnumerable<string> right) =>
        left.OrderBy(v => v, StringComparer.Ordinal)
            .SequenceEqual(right.OrderBy(v => v, StringComparer.Ordinal), StringComparer.Ordinal);

    /// <summary>Resolves a pack-relative path and refuses to leave the pack folder.</summary>
    public static string? ResolveInside(string root, string relative)
    {
        try
        {
            var fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var full = Path.GetFullPath(Path.Combine(root, relative));
            return full.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase) ? full : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Accepts only a relative target path inside the game product folder.</summary>
    public static string? NormalizeTarget(string target)
    {
        if (string.IsNullOrWhiteSpace(target) || Path.IsPathRooted(target))
        {
            return null;
        }

        var normalized = target.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
        var segments = normalized.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || segments.Any(s => s == ".."))
        {
            return null;
        }

        return string.Join(Path.DirectorySeparatorChar, segments);
    }
}
