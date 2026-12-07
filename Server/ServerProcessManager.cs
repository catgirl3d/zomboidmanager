using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace ZomboidManager;

public class ServerProcessManager
{
    private Process? _managedProcess;
    private string? _serverWorkingDirectory;
    private string? _lastStartBatPath;
    private readonly HashSet<int> _launchedConsolePids = new();
    private readonly object _sync = new();
    private readonly WmicFieldCache _wmicCache = new();

    public event Action<string>? LogReceived;
    public event Action<int, long>? ProcessExited;

    public bool IsManagedProcessRunning
    {
        get
        {
            lock (_sync)
            {
                return _managedProcess is { HasExited: false };
            }
        }
    }

    public int? ManagedProcessId
    {
        get
        {
            lock (_sync)
            {
                return _managedProcess is { HasExited: false } ? _managedProcess.Id : null;
            }
        }
    }

    /// <summary>True when the configured server's Java process is running.</summary>
    public bool IsPzServerJavaRunning() => LookupOwnedServer().Process is not null;

    /// <summary>
    /// Returns the target PZ Java process without treating the launcher cmd.exe as the server.
    /// When launchedAfterUtc is supplied, older processes are ignored so a stale PID cannot
    /// keep a new launch in the wrong state. An inspection failure is reported as
    /// Indeterminate, not as a confirmed absence.
    /// </summary>
    public PzServerProcessLookupResult LookupRunningServer(DateTime? launchedAfterUtc = null) =>
        LookupServer(launchedAfterUtc, requireOwnership: false);

    /// <summary>
    /// Like <see cref="LookupRunningServer"/>, but ignores PZ servers outside this manager's
    /// configured server folder or start script. With no configured context, the unscoped
    /// lookup is used.
    /// </summary>
    public PzServerProcessLookupResult LookupOwnedServer(DateTime? launchedAfterUtc = null)
    {
        string? serverDir;
        string? batPath;
        lock (_sync)
        {
            serverDir = _serverWorkingDirectory;
            batPath = _lastStartBatPath;
        }

        return string.IsNullOrWhiteSpace(serverDir) && string.IsNullOrWhiteSpace(batPath)
            ? LookupServer(launchedAfterUtc, requireOwnership: false)
            : LookupServer(launchedAfterUtc, requireOwnership: true);
    }

    private PzServerProcessLookupResult LookupServer(DateTime? launchedAfterUtc, bool requireOwnership)
    {
        string? serverDir;
        string? batPath;
        lock (_sync)
        {
            serverDir = _serverWorkingDirectory;
            batPath = _lastStartBatPath;
        }

        PzServerProcessInfo? newest = null;
        bool inspectionFailed = false;

        foreach (string processName in new[] { "java", "javaw" })
        {
            Process[] processes;
            try
            {
                processes = Process.GetProcessesByName(processName);
            }
            catch
            {
                inspectionFailed = true;
                continue;
            }

            foreach (Process javaProcess in processes)
            {
                try
                {
                    DateTime startedUtc = TryGetStartTimeUtc(javaProcess);
                    bool isPzServer = TryClassifyPzServerJavaProcess(
                        javaProcess,
                        startedUtc,
                        serverDir,
                        batPath,
                        out bool processInspectionFailed);
                    if (processInspectionFailed)
                        inspectionFailed = true;
                    if (!isPzServer)
                        continue;

                    if (requireOwnership
                        && !IsOwnedByThisServer(javaProcess, startedUtc, serverDir, batPath))
                    {
                        continue;
                    }

                    if (launchedAfterUtc.HasValue)
                    {
                        if (startedUtc == DateTime.MinValue)
                        {
                            inspectionFailed = true;
                            continue;
                        }

                        if (startedUtc < launchedAfterUtc.Value.AddSeconds(-10))
                            continue;
                    }

                    string? commandLine = ReadWmicField(javaProcess.Id, startedUtc, "CommandLine").Value;
                    var candidate = new PzServerProcessInfo(javaProcess.Id, startedUtc, commandLine);
                    if (newest is null
                        || newest.StartedUtc == DateTime.MinValue
                        || (candidate.StartedUtc != DateTime.MinValue
                            && candidate.StartedUtc > newest.StartedUtc))
                    {
                        newest = candidate;
                    }
                }
                catch
                {
                    inspectionFailed = true;
                }
                finally
                {
                    javaProcess.Dispose();
                }
            }
        }

        if (newest is not null)
            return PzServerProcessLookupResult.FromProcess(newest);

        return inspectionFailed
            ? PzServerProcessLookupResult.Indeterminate
            : PzServerProcessLookupResult.Missing;
    }

    private static DateTime TryGetStartTimeUtc(Process process)
    {
        try
        {
            return process.StartTime.ToUniversalTime();
        }
        catch
        {
            return DateTime.MinValue;
        }
    }

    public Process StartServer(string batFilePath, bool embedConsole = true, long launchId = 0)
    {
        if (!File.Exists(batFilePath))
            throw new FileNotFoundException($"Start file not found: {batFilePath}", batFilePath);

        StopManagedProcess();

        string workingDir = Path.GetDirectoryName(batFilePath) ?? string.Empty;

        // Visible console: PZ/Java barely flush logs to redirected pipes, so users saw an empty
        // live console and thought Start did nothing. ConsoleGuard keeps the manager open.
        var startInfo = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/s /c \"\"{batFilePath}\"\"",
            WorkingDirectory = workingDir,
            UseShellExecute = false,
            CreateNoWindow = false
        };

        Process? process = Process.Start(startInfo);
        if (process is null)
            throw new InvalidOperationException($"Failed to start process: {batFilePath}");

        ConsoleGuard.DetachFromConsole();

        lock (_sync)
        {
            _managedProcess = process;
            _serverWorkingDirectory = workingDir;
            _lastStartBatPath = batFilePath;
            _launchedConsolePids.Add(process.Id);
        }

        process.EnableRaisingEvents = true;
        process.Exited += (_, _) =>
        {
            try
            {
                bool isCurrent;
                lock (_sync)
                {
                    // Ignore exits from a process we already replaced/stopped so a late
                    // Exited callback cannot clear boot/Discord state for a newer launch.
                    isCurrent = ReferenceEquals(_managedProcess, process);
                    if (isCurrent)
                        _managedProcess = null;
                    _launchedConsolePids.Remove(process.Id);
                }

                if (!isCurrent)
                    return;

                int? exitCode = null;
                try
                {
                    exitCode = process.ExitCode;
                }
                catch
                {
                    // exit code is not always available; keep it unknown
                }

                string exitCodeText = exitCode.HasValue
                    ? exitCode.Value < 0
                        ? $"{exitCode.Value} (0x{exitCode.Value:X8})"
                        : exitCode.Value.ToString()
                    : "unknown";

                if (exitCode is not 0)
                {
                    AppLog.Write(
                        $"Server console exited with code {exitCodeText} "
                        + $"(launch {launchId}, pid {process.Id}, bat {batFilePath}).");
                }

                LogReceived?.Invoke(exitCode is 0
                    ? "[server console process exited]"
                    : $"[server console process exited with code {exitCodeText}]");

                ProcessExited?.Invoke(process.Id, launchId);
            }
            catch (Exception ex)
            {
                try { LogReceived?.Invoke("ProcessExited handler error: " + ex.Message); }
                catch { /* ignore */ }
            }
        };

        _ = embedConsole;
        LogReceived?.Invoke("Server .bat launched in a separate console window.");
        LogReceived?.Invoke($"File: {batFilePath}");

        return process;
    }

    public void StopManagedProcess()
    {
        Process? process;
        lock (_sync)
        {
            process = _managedProcess;
            _managedProcess = null;
            if (process is not null)
                _launchedConsolePids.Remove(process.Id);
        }

        if (process is null)
            return;

        try
        {
            if (!process.HasExited)
            {
                RunTaskKill(process.Id);
                process.WaitForExit(3000);
            }
        }
        catch (Exception ex)
        {
            try { LogReceived?.Invoke("StopManagedProcess failed: " + ex.Message); }
            catch { /* ignore */ }
        }
        finally
        {
            try
            {
                process.Dispose();
            }
            catch
            {
                // ignore
            }

            ConsoleGuard.DetachFromConsole();
        }
    }

    public List<string> KillServerTree()
    {
        var messages = new List<string>();
        string? serverDir;
        string? batPath;
        lock (_sync)
        {
            serverDir = _serverWorkingDirectory;
            batPath = _lastStartBatPath;
        }

        StopManagedProcess();

        List<Process> pzJava = EnumeratePzServerJavaProcesses(serverDir, batPath).ToList();
        if (pzJava.Count == 0)
        {
            messages.Add("No running Project Zomboid Java processes found.");
        }
        else
        {
            foreach (Process javaProcess in pzJava)
            {
                try
                {
                    int pid = javaProcess.Id;
                    RunTaskKill(pid);
                    messages.Add($"Terminated Project Zomboid Java process (PID {pid}).");
                }
                catch (Exception ex)
                {
                    messages.Add($"Could not terminate PZ Java process (PID {javaProcess.Id}): {ex.Message}");
                }
                finally
                {
                    javaProcess.Dispose();
                }
            }
        }

        messages.AddRange(CloseOrphanServerConsoles());
        ConsoleGuard.DetachFromConsole();
        return messages;
    }

    /// <summary>
    /// Closes leftover manager-launched cmd consoles, or cmd processes whose command line
    /// clearly references this server's StartServer .bat. Title-only matching is not used.
    /// </summary>
    public List<string> CloseOrphanServerConsoles()
    {
        var messages = new List<string>();
        HashSet<int> launched;
        string? batPath;
        string? serverDir;
        lock (_sync)
        {
            launched = new HashSet<int>(_launchedConsolePids);
            batPath = _lastStartBatPath;
            serverDir = _serverWorkingDirectory;
        }

        try
        {
            foreach (Process cmd in Process.GetProcessesByName("cmd"))
            {
                try
                {
                    int pid = cmd.Id;
                    bool ours = launched.Contains(pid);
                    if (!ours)
                    {
                        string? commandLine = ProbeWmicField(pid, "CommandLine").Value;
                        if (!IsOurServerConsoleCommandLine(commandLine, batPath, serverDir))
                            continue;
                    }

                    string title = cmd.MainWindowTitle ?? string.Empty;
                    RunTaskKill(pid);
                    lock (_sync)
                        _launchedConsolePids.Remove(pid);
                    messages.Add(
                        string.IsNullOrWhiteSpace(title)
                            ? $"Closed leftover server console (PID {pid})."
                            : $"Closed leftover server console (PID {pid}, title=\"{title}\").");
                }
                catch (Exception ex)
                {
                    messages.Add($"Could not close cmd PID {cmd.Id}: {ex.Message}");
                }
                finally
                {
                    cmd.Dispose();
                }
            }
        }
        catch (Exception ex)
        {
            messages.Add($"CloseOrphanServerConsoles failed: {ex.Message}");
        }

        return messages;
    }

    /// <summary>
    /// Remember the configured server folder even before the first Start from this session,
    /// so Stop can still identify PZ Java started earlier / outside the manager.
    /// </summary>
    public void SetServerContext(string? serverPath, string? startBatNameOrPath)
    {
        lock (_sync)
        {
            _serverWorkingDirectory = string.IsNullOrWhiteSpace(serverPath)
                ? null
                : serverPath.Trim();
            _lastStartBatPath = null;

            if (string.IsNullOrWhiteSpace(startBatNameOrPath))
                return;

            string bat = startBatNameOrPath.Trim();
            if (Path.IsPathRooted(bat))
                _lastStartBatPath = bat;
            else if (!string.IsNullOrWhiteSpace(_serverWorkingDirectory))
                _lastStartBatPath = Path.Combine(_serverWorkingDirectory, bat);
        }
    }

    internal (string? ServerDirectory, string? StartBatPath) ConfiguredContext
    {
        get
        {
            lock (_sync)
                return (_serverWorkingDirectory, _lastStartBatPath);
        }
    }

    private IEnumerable<Process> EnumeratePzServerJavaProcesses(
        string? serverDir = null,
        string? batPath = null)
    {
        lock (_sync)
        {
            serverDir ??= _serverWorkingDirectory;
            batPath ??= _lastStartBatPath;
        }

        Process[] javaProcesses = Process.GetProcessesByName("java");
        foreach (Process javaProcess in javaProcesses)
        {
            bool keep = false;
            try
            {
                DateTime startedUtc = TryGetStartTimeUtc(javaProcess);
                keep = TryClassifyPzServerJavaProcess(
                    javaProcess,
                    startedUtc,
                    serverDir,
                    batPath,
                    out _)
                    && IsOwnedByThisServer(javaProcess, startedUtc, serverDir, batPath);
            }
            catch
            {
                keep = false;
            }

            if (keep)
                yield return javaProcess;
            else
                javaProcess.Dispose();
        }
    }

    private bool TryClassifyPzServerJavaProcess(
        Process process,
        DateTime startedUtc,
        string? serverDir,
        string? batPath,
        out bool inspectionFailed)
    {
        inspectionFailed = false;
        string? imagePath = null;
        try
        {
            imagePath = process.MainModule?.FileName;
        }
        catch
        {
            // Access denied for some system processes — fall through to WMIC.
        }

        if (LooksLikePzServerPath(imagePath, serverDir))
            return true;

        WmicFieldResult commandLineResult = ReadWmicField(process.Id, startedUtc, "CommandLine");
        string? commandLine = commandLineResult.Value;
        if (LooksLikePzServerCommandLine(commandLine, serverDir, batPath))
            return true;

        string? executablePath = ReadWmicField(process.Id, startedUtc, "ExecutablePath").Value;
        if (LooksLikePzServerPath(executablePath, serverDir))
            return true;

        // A successful command-line query is enough to rule this process out.
        // Only when that query itself failed do we have to admit uncertainty.
        inspectionFailed = commandLineResult.Failed;
        return false;
    }

    private static bool LooksLikePzServerPath(string? path, string? serverDir)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        if (ContainsPzFingerprint(path))
            return true;

        return IsUnderDirectory(path, serverDir);
    }

    private static bool IsUnderDirectory(string? path, string? directory)
    {
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(directory))
            return false;

        try
        {
            string normalizedDirectory = Path.GetFullPath(directory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string normalizedPath = Path.GetFullPath(path);
            return normalizedPath.StartsWith(
                normalizedDirectory + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private bool IsOwnedByThisServer(
        Process process,
        DateTime startedUtc,
        string? serverDir,
        string? batPath)
    {
        string? imagePath = null;
        try
        {
            imagePath = process.MainModule?.FileName;
        }
        catch
        {
            // Access denied — fall through to WMIC.
        }

        string? commandLine = ReadWmicField(process.Id, startedUtc, "CommandLine").Value;
        string? executablePath = ReadWmicField(process.Id, startedUtc, "ExecutablePath").Value;
        return IsOwnedByThisServer(imagePath, commandLine, executablePath, serverDir, batPath);
    }

    internal static bool IsOwnedByThisServer(
        string? imagePath,
        string? commandLine,
        string? executablePath,
        string? serverDir,
        string? batPath)
    {
        string? batDirectory = GetRootedDirectory(batPath);
        return IsUnderDirectory(imagePath, serverDir)
            || IsUnderDirectory(executablePath, serverDir)
            || IsUnderDirectory(imagePath, batDirectory)
            || IsUnderDirectory(executablePath, batDirectory)
            || CommandLineContainsPath(commandLine, batPath)
            || CommandLineContainsPath(commandLine, batDirectory)
            || CommandLineContainsPath(commandLine, serverDir);
    }

    private static string? GetRootedDirectory(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path))
            return null;

        return Path.GetDirectoryName(path);
    }

    private static bool CommandLineContainsPath(string? commandLine, string? path)
    {
        if (string.IsNullOrWhiteSpace(commandLine) || string.IsNullOrWhiteSpace(path))
            return false;

        string needle = path.TrimEnd('\\', '/');
        if (needle.Length == 0)
            return false;

        int index = commandLine.IndexOf(needle, StringComparison.OrdinalIgnoreCase);
        while (index >= 0)
        {
            bool startsAtBoundary = index == 0
                || commandLine[index - 1] is '"' or ';' or ' ' or '\t' or '=';
            int end = index + needle.Length;
            bool endsAtBoundary = end == commandLine.Length
                || commandLine[end] is '\\' or '/' or '"' or ';' or ' ' or '\t';
            if (startsAtBoundary && endsAtBoundary)
                return true;

            index = commandLine.IndexOf(needle, index + 1, StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    private static bool LooksLikePzServerCommandLine(string? commandLine, string? serverDir, string? batPath)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
            return false;

        if (ContainsPzFingerprint(commandLine))
            return true;

        if (!string.IsNullOrWhiteSpace(batPath)
            && commandLine.Contains(Path.GetFileName(batPath), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(serverDir)
            && commandLine.Contains(serverDir.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    internal static bool IsOurServerConsoleCommandLine(string? commandLine, string? batPath, string? serverDir)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
            return false;

        if (CommandLineContainsPath(commandLine, batPath))
            return true;

        return CommandLineContainsPath(commandLine, serverDir)
            && (commandLine.Contains("StartServer", StringComparison.OrdinalIgnoreCase)
                || commandLine.Contains("ProjectZomboid", StringComparison.OrdinalIgnoreCase));
    }

    private static bool ContainsPzFingerprint(string value) =>
        value.Contains("zombie.network.GameServer", StringComparison.OrdinalIgnoreCase)
        || value.Contains("ProjectZomboid", StringComparison.OrdinalIgnoreCase)
        || value.Contains("Project Zomboid", StringComparison.OrdinalIgnoreCase)
        || value.Contains("ZomboidDedicatedServer", StringComparison.OrdinalIgnoreCase);

    private WmicFieldResult ReadWmicField(int pid, DateTime startedUtc, string field) =>
        _wmicCache.GetOrProbe(
            pid,
            field,
            startedUtc,
            DateTime.UtcNow,
            () => ProbeWmicField(pid, field));

    private static WmicFieldResult ProbeWmicField(int pid, string fieldName)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "wmic",
                Arguments = $"process where processid={pid} get {fieldName} /VALUE",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8
            };

            using Process? probe = Process.Start(psi);
            if (probe is null)
                return new WmicFieldResult(null, true);

            Task<string> outputTask = probe.StandardOutput.ReadToEndAsync();
            _ = probe.StandardError.ReadToEndAsync();
            if (!probe.WaitForExit(2000))
            {
                try { probe.Kill(); } catch { /* best effort */ }
                return new WmicFieldResult(null, true);
            }

            if (!outputTask.Wait(1000))
            {
                try { probe.Kill(); } catch { /* best effort */ }
                return new WmicFieldResult(null, true);
            }

            string output = outputTask.GetAwaiter().GetResult();
            if (probe.ExitCode != 0 && string.IsNullOrWhiteSpace(output))
                return new WmicFieldResult(null, true);

            Regex regex = new(
                $"^{Regex.Escape(fieldName)}=(.*)$",
                RegexOptions.IgnoreCase | RegexOptions.Multiline);
            Match match = regex.Match(output);
            if (!match.Success)
                return new WmicFieldResult(null, false);

            string value = match.Groups[1].Value.Trim();
            return new WmicFieldResult(
                string.IsNullOrWhiteSpace(value) ? null : value,
                false);
        }
        catch
        {
            return new WmicFieldResult(null, true);
        }
    }

    private static void RunTaskKill(int pid)
    {
        var killInfo = new ProcessStartInfo
        {
            FileName = "taskkill",
            Arguments = $"/F /T /PID {pid}",
            CreateNoWindow = true,
            UseShellExecute = false
        };

        using Process? killProcess = Process.Start(killInfo);
        killProcess?.WaitForExit(5000);
    }
}
