namespace ZomboidManager;

/// <summary>
/// Finds an existing SteamCMD installation and defines the app-managed install location.
/// </summary>
public static class SteamCmdLocator
{
    public static string ManagedDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ZomboidManager",
        "SteamCMD");

    public static string ManagedExecutablePath => Path.Combine(ManagedDirectory, "steamcmd.exe");

    /// <summary>Configured path first, then the server folder, managed install, common location, and PATH.</summary>
    public static string? Resolve(string? configuredPath, string? serverPath = null) =>
        Resolve(configuredPath, DefaultCandidates(serverPath));

    public static string? Resolve(string? configuredPath, IEnumerable<string?> candidates)
    {
        if (IsExistingFile(configuredPath))
            return configuredPath;

        foreach (string? candidate in candidates)
        {
            if (IsExistingFile(candidate))
                return candidate;
        }

        return null;
    }

    public static IReadOnlyList<string> DefaultCandidates(string? serverPath = null)
    {
        var candidates = new List<string>();
        AddServerCandidates(candidates, serverPath);
        candidates.Add(ManagedExecutablePath);

        string? systemRoot = Path.GetPathRoot(Environment.SystemDirectory);
        if (!string.IsNullOrWhiteSpace(systemRoot))
            candidates.Add(Path.Combine(systemRoot, "steamcmd", "steamcmd.exe"));

        candidates.AddRange(PathCandidates(Environment.GetEnvironmentVariable("PATH")));
        return candidates;
    }

    private static void AddServerCandidates(List<string> candidates, string? serverPath)
    {
        if (string.IsNullOrWhiteSpace(serverPath))
            return;

        candidates.Add(Path.Combine(serverPath, "steamcmd.exe"));
        candidates.Add(Path.Combine(serverPath, "_steamcmd", "steamcmd.exe"));
        candidates.Add(Path.Combine(serverPath, "steamcmd", "steamcmd.exe"));
    }

    public static IEnumerable<string> PathCandidates(string? pathVariable)
    {
        if (string.IsNullOrWhiteSpace(pathVariable))
            yield break;

        foreach (string raw in pathVariable.Split(
            Path.PathSeparator,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string directory = raw.Trim().Trim('"');
            if (directory.Length == 0)
                continue;

            yield return Path.Combine(directory, "steamcmd.exe");
        }
    }

    private static bool IsExistingFile(string? path) =>
        !string.IsNullOrWhiteSpace(path) && File.Exists(path);
}
