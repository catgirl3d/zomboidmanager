using System.Text.RegularExpressions;

namespace ZomboidManager;

public enum ServerDataPathSource
{
    None,
    ActualCachedir,
    StartBat,
    ExplicitDataPath,
    ZomboidUserPath,
    LastIniFile,
    PortableServerPath,
    UserProfile
}

public sealed record ServerDataPathResolution(
    string? DataPath,
    ServerDataPathSource Source,
    IReadOnlyList<string> Candidates,
    bool IsRuntimeAuthoritative);

/// <summary>
/// Resolves the Zomboid data folder for a server launch. Runtime resolution follows the actual
/// Java -cachedir when known; configured resolution keeps the user's explicit setting.
/// </summary>
public static class ServerDataPathResolver
{
    private static readonly Regex CachedirRegex = new(
        @"-cachedir\s*=\s*(?:""([^""]*)""|'([^']*)'|(\S+))",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex CachedirArgRegex = new(
        @"(?:^|\s)-cachedir\s+(?:""([^""]*)""|'([^']*)'|(\S+))",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static ServerDataPathResolution ResolveRuntime(
        AppConfig config,
        string? startBatPath,
        string? javaCommandLine,
        Func<string, bool>? directoryExists = null)
    {
        string? actualCachedir = TryGetCachedirFromCommandLine(javaCommandLine);
        if (!string.IsNullOrWhiteSpace(actualCachedir))
        {
            string path = Path.GetFullPath(actualCachedir);
            return new ServerDataPathResolution(
                path,
                ServerDataPathSource.ActualCachedir,
                new[] { path },
                IsRuntimeAuthoritative: true);
        }

        var candidates = new List<(string Path, ServerDataPathSource Source)>();
        AddCandidate(candidates, TryGetCachedirFromBat(startBatPath), ServerDataPathSource.StartBat);
        candidates.AddRange(BuildConfiguredCandidates(config));
        return ChooseResolution(candidates, directoryExists, isRuntimeAuthoritative: false);
    }

    public static ServerDataPathResolution ResolveConfigured(
        AppConfig config,
        Func<string, bool>? directoryExists = null)
    {
        if (!string.IsNullOrWhiteSpace(config.ZomboidDataPath))
        {
            string explicitPath = config.ZomboidDataPath.Trim().Trim('"');
            return new ServerDataPathResolution(
                explicitPath,
                ServerDataPathSource.ExplicitDataPath,
                new[] { explicitPath },
                IsRuntimeAuthoritative: false);
        }

        return ChooseResolution(
            BuildConfiguredCandidates(config),
            directoryExists,
            isRuntimeAuthoritative: false);
    }

    private static List<(string Path, ServerDataPathSource Source)> BuildConfiguredCandidates(AppConfig config)
    {
        var candidates = new List<(string Path, ServerDataPathSource Source)>();
        AddCandidate(candidates, config.ZomboidDataPath, ServerDataPathSource.ExplicitDataPath);
        AddCandidate(candidates, TryGetFromLastIni(config.LastIniFilePath), ServerDataPathSource.LastIniFile);
        AddCandidate(candidates, Combine(config.ServerPath, "Zomboid"), ServerDataPathSource.PortableServerPath);
        AddCandidate(candidates, config.ZomboidUserPath, ServerDataPathSource.ZomboidUserPath);
        AddCandidate(
            candidates,
            Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Zomboid"),
            ServerDataPathSource.UserProfile);
        return candidates;
    }

    private static ServerDataPathResolution ChooseResolution(
        List<(string Path, ServerDataPathSource Source)> candidates,
        Func<string, bool>? directoryExists,
        bool isRuntimeAuthoritative)
    {
        Func<string, bool> exists = directoryExists ?? Directory.Exists;
        (string Path, ServerDataPathSource Source) chosen = candidates
            .FirstOrDefault(candidate => exists(candidate.Path));
        if (string.IsNullOrWhiteSpace(chosen.Path) && candidates.Count > 0)
            chosen = candidates[0];

        return new ServerDataPathResolution(
            string.IsNullOrWhiteSpace(chosen.Path) ? null : chosen.Path,
            chosen.Source,
            candidates
                .Select(candidate => candidate.Path)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            isRuntimeAuthoritative);
    }

    public static string? TryGetCachedirFromCommandLine(string? commandLine)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
            return null;

        Match match = CachedirRegex.Match(commandLine);
        if (!match.Success)
            match = CachedirArgRegex.Match(commandLine);
        if (!match.Success)
            return null;

        string value = FirstGroupValue(match);
        return NormalizePath(value, baseDirectory: null);
    }

    public static string? TryGetCachedirFromBat(string? batPath)
    {
        if (string.IsNullOrWhiteSpace(batPath) || !File.Exists(batPath))
            return null;

        try
        {
            return TryGetCachedirFromBatText(File.ReadAllText(batPath), batPath);
        }
        catch
        {
            return null;
        }
    }

    public static string? TryGetCachedirFromBatText(string batText, string batPath)
    {
        if (string.IsNullOrWhiteSpace(batText) || string.IsNullOrWhiteSpace(batPath))
            return null;

        string? batDirectory = Path.GetDirectoryName(Path.GetFullPath(batPath));
        if (string.IsNullOrWhiteSpace(batDirectory))
            return null;

        var results = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match match in CachedirRegex.Matches(batText))
        {
            string raw = FirstGroupValue(match);
            if (string.IsNullOrWhiteSpace(raw))
                continue;

            if (raw.Contains('~', StringComparison.Ordinal))
            {
                string? expanded = ExpandBatchFolder(raw, batDirectory);
                if (string.IsNullOrWhiteSpace(expanded))
                    continue;
                raw = expanded;
            }
            else if (raw.Contains('%'))
            {
                // Unresolved %VARIABLE% — do not guess.
                continue;
            }

            string? normalized = NormalizePath(raw, batDirectory);
            if (!string.IsNullOrWhiteSpace(normalized))
                results.Add(normalized);
        }

        return results.Count == 1 ? results.First() : null;
    }

    private static string? ExpandBatchFolder(string raw, string batDirectory)
    {
        string value = Regex.Replace(
            raw,
            @"%~dp0\\?",
            _ => batDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                 + Path.DirectorySeparatorChar,
            RegexOptions.IgnoreCase);

        return value.Contains('%', StringComparison.Ordinal) ? null : value;
    }

    private static string? NormalizePath(string? value, string? baseDirectory)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        string path = value.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(path) || path.Contains('%', StringComparison.Ordinal))
            return null;

        try
        {
            if (!Path.IsPathRooted(path))
            {
                if (string.IsNullOrWhiteSpace(baseDirectory))
                    return null;
                path = Path.Combine(baseDirectory, path);
            }

            return Path.GetFullPath(path)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
        catch
        {
            return null;
        }
    }

    private static string? TryGetFromLastIni(string? lastIniPath)
    {
        if (string.IsNullOrWhiteSpace(lastIniPath))
            return null;

        try
        {
            string fullPath = Path.GetFullPath(lastIniPath.Trim().Trim('"'));
            string? serverDirectory = Path.GetDirectoryName(fullPath);
            if (string.IsNullOrWhiteSpace(serverDirectory)
                || !string.Equals(Path.GetFileName(serverDirectory), "Server", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return Path.GetDirectoryName(serverDirectory);
        }
        catch
        {
            return null;
        }
    }

    private static string? Combine(string? basePath, string child)
    {
        if (string.IsNullOrWhiteSpace(basePath))
            return null;

        try
        {
            return Path.GetFullPath(Path.Combine(basePath.Trim().Trim('"'), child));
        }
        catch
        {
            return null;
        }
    }

    private static void AddCandidate(
        List<(string Path, ServerDataPathSource Source)> candidates,
        string? path,
        ServerDataPathSource source)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;
        candidates.Add((path, source));
    }

    private static string FirstGroupValue(Match match)
    {
        for (int i = 1; i < match.Groups.Count; i++)
        {
            if (match.Groups[i].Success)
                return match.Groups[i].Value;
        }

        return string.Empty;
    }
}
