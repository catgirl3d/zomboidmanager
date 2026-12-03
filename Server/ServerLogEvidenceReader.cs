namespace ZomboidManager;

public sealed record ServerLogScanResult(
    bool Found,
    string? FilePath,
    IReadOnlyList<string> CheckedFiles);

/// <summary>
/// Tails Project Zomboid server logs and looks for the boot-complete marker.
/// Files that existed before the watch are treated as historical: only newly appended
/// lines are read. A file created after the watch/session started is read from the beginning.
/// </summary>
public sealed class ServerLogEvidenceReader
{
    private readonly Dictionary<string, FileState> _files =
        new(StringComparer.OrdinalIgnoreCase);

    public void Reset(IEnumerable<string> roots)
    {
        _files.Clear();

        foreach (string file in EnumerateCandidateFiles(roots))
        {
            try
            {
                var info = new FileInfo(file);
                if (!info.Exists)
                    continue;
                _files[file] = new FileState(info.Length, info.CreationTimeUtc);
            }
            catch
            {
                // inaccessible file — it will be retried by Scan
            }
        }
    }

    /// <summary>
    /// Seeds positions relative to a server process start. Files created by the current
    /// session are read from the beginning; older files are skipped to EOF.
    /// </summary>
    public void ResetForSession(IEnumerable<string> roots, DateTime sessionStartedUtc)
    {
        _files.Clear();

        foreach (string file in EnumerateCandidateFiles(roots))
        {
            try
            {
                var info = new FileInfo(file);
                if (!info.Exists)
                    continue;
                long offset = info.CreationTimeUtc >= sessionStartedUtc.AddSeconds(-2)
                    ? 0L
                    : info.Length;
                _files[file] = new FileState(offset, info.CreationTimeUtc);
            }
            catch
            {
                // inaccessible file — it will be retried by Scan
            }
        }
    }

    public ServerLogScanResult Scan(IEnumerable<string> roots, DateTime sessionStartedUtc)
    {
        var checkedFiles = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string file in EnumerateCandidateFiles(roots))
        {
            if (!seen.Add(file))
                continue;

            checkedFiles.Add(file);

            try
            {
                if (ScanFile(file, sessionStartedUtc))
                    return new ServerLogScanResult(true, file, checkedFiles);
            }
            catch
            {
                // locked/deleted/replaced mid-read — retry on the next tick
            }
        }

        return new ServerLogScanResult(false, null, checkedFiles);
    }

    private bool ScanFile(string file, DateTime sessionStartedUtc)
    {
        var info = new FileInfo(file);
        if (!info.Exists)
            return false;

        if (!_files.TryGetValue(file, out FileState? state)
            || state.CreationTimeUtc != info.CreationTimeUtc)
        {
            long offset = info.CreationTimeUtc >= sessionStartedUtc.AddSeconds(-2)
                ? 0L
                : info.Length;
            state = new FileState(offset, info.CreationTimeUtc);
        }

        if (info.Length < state.Position)
        {
            state = new FileState(0L, info.CreationTimeUtc);
        }

        if (info.Length == state.Position)
        {
            _files[file] = state;
            return false;
        }

        using var stream = new FileStream(
            file,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
        stream.Seek(state.Position, SeekOrigin.Begin);
        using var reader = new StreamReader(stream);

        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (!LineContainsStartedMarker(line))
                continue;

            _files[file] = new FileState(stream.Position, state.CreationTimeUtc);
            return true;
        }

        _files[file] = new FileState(stream.Position, state.CreationTimeUtc);
        return false;
    }

    public static bool LineContainsStartedMarker(string? line) =>
        !string.IsNullOrEmpty(line)
        && line.Contains("SERVER STARTED", StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<string> EnumerateCandidateFiles(IEnumerable<string> roots)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string root in roots ?? Array.Empty<string>())
        {
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                continue;

            foreach (string name in new[] { "server-console.txt", "console.txt" })
            {
                string path = Path.Combine(root, name);
                if (File.Exists(path) && seen.Add(path))
                    yield return path;
            }

            foreach (string subfolder in new[] { "Logs", "logs" })
            {
                string directory = Path.Combine(root, subfolder);
                if (!Directory.Exists(directory))
                    continue;

                string[] files;
                try
                {
                    files = Directory.GetFiles(directory, "*.txt", SearchOption.TopDirectoryOnly);
                }
                catch
                {
                    continue;
                }

                foreach (string file in files)
                {
                    if (!IsCandidateLogName(Path.GetFileName(file)))
                        continue;
                    if (seen.Add(file))
                        yield return file;
                }
            }
        }
    }

    private static bool IsCandidateLogName(string fileName)
    {
        if (!fileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            return false;

        return fileName.Contains("DebugLog-server", StringComparison.OrdinalIgnoreCase)
            || (fileName.Contains("DebugLog", StringComparison.OrdinalIgnoreCase)
                && fileName.Contains("server", StringComparison.OrdinalIgnoreCase));
    }

    private sealed record FileState(long Position, DateTime CreationTimeUtc);
}
