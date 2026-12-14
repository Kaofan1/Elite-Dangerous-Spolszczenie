namespace EdSpolszczenie;

/// <summary>One installed product folder of Elite Dangerous.</summary>
public sealed record GameInstall(
    string ProductFolder,
    string RootPath,
    string DisplayName,
    string? LauncherPath,
    bool IsSteam);

public sealed class PackFile
{
    public string Source { get; set; } = "";
    public string Target { get; set; } = "";
}

public sealed class PackManifest
{
    public string Name { get; set; } = "";
    public string Version { get; set; } = "";
    public string? GameVersion { get; set; }
    public string? Description { get; set; }
    public List<PackFile> Files { get; set; } = new();
    public string? StringsFile { get; set; }
}

public sealed class TranslationEntry
{
    public string Key { get; set; } = "";
    public string English { get; set; } = "";
    public string Polish { get; set; } = "";
    public bool Reviewed { get; set; }
    public string? Note { get; set; }
}

public enum IssueSeverity
{
    Info,
    Warning,
    Error
}

public sealed record ValidationIssue(IssueSeverity Severity, string Message, string? Key = null);

public sealed class ValidationReport
{
    public List<ValidationIssue> Issues { get; } = new();
    public int EntryCount { get; set; }
    public int ReviewedCount { get; set; }

    public bool HasErrors => Issues.Any(i => i.Severity == IssueSeverity.Error);

    public void Error(string message, string? key = null) =>
        Issues.Add(new ValidationIssue(IssueSeverity.Error, message, key));

    public void Warning(string message, string? key = null) =>
        Issues.Add(new ValidationIssue(IssueSeverity.Warning, message, key));

    public void Info(string message, string? key = null) =>
        Issues.Add(new ValidationIssue(IssueSeverity.Info, message, key));
}

public sealed class InstallRecord
{
    public string PackName { get; set; } = "";
    public string PackVersion { get; set; } = "";
    public string InstalledAt { get; set; } = "";
    public string BackupDir { get; set; } = "";
    public string ProductPath { get; set; } = "";
    public List<string> Files { get; set; } = new();
}

public sealed class LauncherSettings
{
    public string? PackDir { get; set; }
    public List<string> CustomRoots { get; set; } = new();
}
