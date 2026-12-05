using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;

namespace ZomboidManager;

public sealed record SteamCmdInstallProgress(string Phase, int? Percent);

public sealed record SteamCmdInstallResult(
    bool Success,
    string? ExecutablePath,
    string Message,
    int? ExitCode = null);

/// <summary>
/// Downloads the official SteamCMD archive and runs its first-launch bootstrap.
/// </summary>
public static class SteamCmdInstaller
{
    public const string DownloadUrl = "https://steamcdn-a.akamaihd.net/client/installer/steamcmd.zip";
    public const string ReadyMarkerFileName = "steamcmd-ready.txt";

    private const int BootstrapMaxAttempts = 3;
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(10) };
    private static readonly TimeSpan BootstrapTimeout = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan SelfUpdateTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SelfUpdateStartGrace = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SelfUpdateSettleGap = TimeSpan.FromSeconds(3);

    /// <summary>
    /// SteamCMD's first run hands off to its own updater and exits with code 7.
    /// That is not an installation failure; the client must be checked again after the update.
    /// </summary>
    public static bool ShouldRetryBootstrap(int? exitCode) => exitCode == 7;

    public static async Task<SteamCmdInstallResult> InstallAsync(
        string targetDirectory,
        Action<SteamCmdInstallProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetDirectory);
        Directory.CreateDirectory(targetDirectory);

        string executablePath = Path.Combine(targetDirectory, "steamcmd.exe");
        string markerPath = Path.Combine(targetDirectory, ReadyMarkerFileName);
        if (File.Exists(executablePath))
        {
            if (File.Exists(markerPath))
                return new SteamCmdInstallResult(true, executablePath, "SteamCMD is already installed.");
        }
        else
        {
            string archivePath = Path.Combine(
                Path.GetTempPath(),
                $"zomboidmanager-steamcmd-{Guid.NewGuid():N}.zip");
            try
            {
                progress?.Invoke(new SteamCmdInstallProgress("download", 0));
                await DownloadArchiveAsync(
                    archivePath,
                    percent => progress?.Invoke(new SteamCmdInstallProgress("download", percent)),
                    cancellationToken);

                progress?.Invoke(new SteamCmdInstallProgress("extract", null));
                if (!TryExtractArchive(archivePath, targetDirectory, out _, out string? error))
                {
                    TryDeleteFile(executablePath);
                    return new SteamCmdInstallResult(false, null, error ?? "SteamCMD archive could not be extracted.");
                }
            }
            catch (Exception ex)
            {
                TryDeleteFile(executablePath);
                return new SteamCmdInstallResult(
                    false,
                    null,
                    "SteamCMD could not be downloaded: " + ex.Message);
            }
            finally
            {
                TryDeleteFile(archivePath);
            }
        }

        SteamCmdInstallResult bootstrap = new(false, executablePath, "SteamCMD could not be started.");
        for (int attempt = 1; attempt <= BootstrapMaxAttempts; attempt++)
        {
            progress?.Invoke(new SteamCmdInstallProgress("bootstrap", null));
            bootstrap = await BootstrapAsync(
                executablePath,
                targetDirectory,
                cancellationToken);
            if (bootstrap.Success)
                break;

            if (!ShouldRetryBootstrap(bootstrap.ExitCode))
                break;

            progress?.Invoke(new SteamCmdInstallProgress("selfupdate", null));
            await WaitForSelfUpdateAsync(targetDirectory, cancellationToken);
        }

        if (!bootstrap.Success)
        {
            if (ShouldRetryBootstrap(bootstrap.ExitCode))
            {
                return new SteamCmdInstallResult(
                    false,
                    executablePath,
                    "SteamCMD's first self-update did not finish. Try again in a moment.",
                    bootstrap.ExitCode);
            }

            TryDeleteFile(executablePath);
            TryDeleteFile(markerPath);
            return bootstrap;
        }

        try
        {
            File.WriteAllText(markerPath, DateTime.UtcNow.ToString("o"));
        }
        catch
        {
            // The install works without the marker; it only skips re-download next time.
        }

        return bootstrap;
    }

    public static bool TryExtractArchive(
        string archivePath,
        string targetDirectory,
        out string? executablePath,
        out string? error)
    {
        executablePath = null;
        error = null;
        try
        {
            using (ZipArchive archive = ZipFile.OpenRead(archivePath))
            {
                bool hasExecutable = archive.Entries.Any(entry =>
                    string.Equals(entry.FullName, "steamcmd.exe", StringComparison.OrdinalIgnoreCase));
                if (!hasExecutable)
                {
                    error = "SteamCMD archive does not contain steamcmd.exe.";
                    return false;
                }
            }

            Directory.CreateDirectory(targetDirectory);
            ZipFile.ExtractToDirectory(archivePath, targetDirectory, overwriteFiles: true);

            string candidate = Path.Combine(targetDirectory, "steamcmd.exe");
            if (!File.Exists(candidate))
            {
                error = "SteamCMD archive does not contain steamcmd.exe.";
                return false;
            }

            executablePath = candidate;
            return true;
        }
        catch (Exception ex)
        {
            error = "SteamCMD archive could not be extracted: " + ex.Message;
            return false;
        }
    }

    private static async Task DownloadArchiveAsync(
        string destinationPath,
        Action<int>? reportPercent,
        CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await Http.GetAsync(
            DownloadUrl,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        response.EnsureSuccessStatusCode();

        long? total = response.Content.Headers.ContentLength;
        await using Stream input = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using FileStream output = new(
            destinationPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            81920,
            useAsync: true);

        byte[] buffer = new byte[81920];
        long readTotal = 0;
        int lastPercent = -1;
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            readTotal += read;

            if (total is > 0)
            {
                int percent = (int)Math.Clamp(readTotal * 100 / total.Value, 0, 100);
                if (percent != lastPercent)
                {
                    lastPercent = percent;
                    reportPercent?.Invoke(percent);
                }
            }
        }

        reportPercent?.Invoke(100);
    }

    private static async Task<SteamCmdInstallResult> BootstrapAsync(
        string executablePath,
        string workingDirectory,
        CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = executablePath,
            Arguments = "+login anonymous +quit",
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = workingDirectory
        };

        using var process = new Process { StartInfo = startInfo };
        try
        {
            if (!process.Start())
            {
                return new SteamCmdInstallResult(
                    false,
                    executablePath,
                    "SteamCMD could not be started.");
            }
        }
        catch (Exception ex)
        {
            return new SteamCmdInstallResult(
                false,
                executablePath,
                "SteamCMD could not be started: " + ex.Message);
        }

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(BootstrapTimeout);
        try
        {
            await process.WaitForExitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException)
        {
            try
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
            }
            catch
            {
                // The timeout result is reported even if the process cannot be killed.
            }

            try
            {
                await process.WaitForExitAsync(CancellationToken.None)
                    .WaitAsync(TimeSpan.FromSeconds(10));
            }
            catch
            {
                // Check the process state below.
            }

            bool stillRunning;
            try
            {
                stillRunning = !process.HasExited;
            }
            catch
            {
                stillRunning = true;
            }

            return new SteamCmdInstallResult(
                false,
                executablePath,
                stillRunning
                    ? "SteamCMD initialization timed out and may still be running."
                    : "SteamCMD initialization did not finish in time.");
        }

        if (process.ExitCode != 0)
        {
            return new SteamCmdInstallResult(
                false,
                executablePath,
                $"SteamCMD initialization failed (exit code {process.ExitCode}).",
                process.ExitCode);
        }

        return new SteamCmdInstallResult(true, executablePath, "SteamCMD is ready.", 0);
    }

    private static async Task WaitForSelfUpdateAsync(
        string targetDirectory,
        CancellationToken cancellationToken)
    {
        string normalizedDirectory = Path.GetFullPath(targetDirectory);
        DateTime deadline = DateTime.UtcNow + SelfUpdateTimeout;

        // The stub can exit before the updater process becomes visible.
        await Task.Delay(SelfUpdateStartGrace, cancellationToken);

        while (DateTime.UtcNow < deadline)
        {
            if (!IsSteamCmdRunningFrom(normalizedDirectory))
            {
                await Task.Delay(SelfUpdateSettleGap, cancellationToken);
                if (!IsSteamCmdRunningFrom(normalizedDirectory))
                    return;
            }

            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }
    }

    private static bool IsSteamCmdRunningFrom(string normalizedDirectory)
    {
        foreach (Process process in Process.GetProcessesByName("steamcmd"))
        {
            try
            {
                string? processPath = process.MainModule?.FileName;
                if (string.IsNullOrWhiteSpace(processPath))
                    continue;

                string? processDirectory = Path.GetDirectoryName(processPath);
                if (processDirectory is not null
                    && string.Equals(
                        Path.GetFullPath(processDirectory),
                        normalizedDirectory,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            catch
            {
                // A process that cannot be inspected is not attributed to this install.
            }
            finally
            {
                process.Dispose();
            }
        }

        return false;
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // A failed cleanup is reported through the install result.
        }
    }
}
