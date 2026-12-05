using System.IO.Compression;

namespace ZomboidManager.Tests;

public class SteamCmdInstallerTests
{
    [Fact]
    public void TryExtractArchive_ExtractsSteamCmdExecutable()
    {
        string root = CreateTempRoot();
        try
        {
            string archive = Path.Combine(root, "steamcmd.zip");
            CreateArchive(archive, ("steamcmd.exe", "fake executable"), ("readme.txt", "text"));
            string target = Path.Combine(root, "target");

            bool extracted = SteamCmdInstaller.TryExtractArchive(
                archive,
                target,
                out string? executablePath,
                out string? error);

            Assert.True(extracted, error);
            Assert.Equal(Path.Combine(target, "steamcmd.exe"), executablePath);
            Assert.True(File.Exists(executablePath));
            Assert.True(File.Exists(Path.Combine(target, "readme.txt")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void TryExtractArchive_RejectsArchiveWithoutSteamCmdExecutable()
    {
        string root = CreateTempRoot();
        try
        {
            string archive = Path.Combine(root, "steamcmd.zip");
            CreateArchive(archive, ("other.exe", "not steamcmd"));
            string target = Path.Combine(root, "target");

            bool extracted = SteamCmdInstaller.TryExtractArchive(
                archive,
                target,
                out string? executablePath,
                out string? error);

            Assert.False(extracted);
            Assert.Null(executablePath);
            Assert.Contains("steamcmd.exe", error);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void TryExtractArchive_RejectsCorruptArchive()
    {
        string root = CreateTempRoot();
        try
        {
            string archive = Path.Combine(root, "steamcmd.zip");
            File.WriteAllText(archive, "this is not a zip archive");
            string target = Path.Combine(root, "target");

            bool extracted = SteamCmdInstaller.TryExtractArchive(
                archive,
                target,
                out string? executablePath,
                out string? error);

            Assert.False(extracted);
            Assert.Null(executablePath);
            Assert.False(string.IsNullOrWhiteSpace(error));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void TryExtractArchive_RejectsArchiveWithoutSteamCmdExecutable_EvenWhenTargetHasStaleExe()
    {
        string root = CreateTempRoot();
        try
        {
            string archive = Path.Combine(root, "steamcmd.zip");
            CreateArchive(archive, ("other.exe", "not steamcmd"));
            string target = Path.Combine(root, "target");
            Directory.CreateDirectory(target);
            File.WriteAllText(Path.Combine(target, "steamcmd.exe"), "stale");

            bool extracted = SteamCmdInstaller.TryExtractArchive(
                archive,
                target,
                out string? executablePath,
                out string? error);

            Assert.False(extracted);
            Assert.Null(executablePath);
            Assert.Contains("steamcmd.exe", error);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task InstallAsync_RemovesUnbootstrappedExecutable_WhenBootstrapFails()
    {
        string root = CreateTempRoot();
        try
        {
            string executable = Path.Combine(root, "steamcmd.exe");
            File.WriteAllText(executable, "not a real executable");

            SteamCmdInstallResult result = await SteamCmdInstaller.InstallAsync(root);

            Assert.False(result.Success);
            Assert.False(File.Exists(executable));
            Assert.False(File.Exists(Path.Combine(root, SteamCmdInstaller.ReadyMarkerFileName)));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData(7, true)]
    [InlineData(0, false)]
    [InlineData(8, false)]
    [InlineData(null, false)]
    public void ShouldRetryBootstrap_OnlyWhenSteamCmdIsHandingOffItsSelfUpdate(
        int? exitCode,
        bool expected)
    {
        Assert.Equal(expected, SteamCmdInstaller.ShouldRetryBootstrap(exitCode));
    }

    [Fact]
    public async Task InstallAsync_ReusesCompletedInstall_WithoutDownloading()
    {
        string root = CreateTempRoot();
        try
        {
            string executable = Path.Combine(root, "steamcmd.exe");
            File.WriteAllText(executable, "fake executable");
            File.WriteAllText(
                Path.Combine(root, SteamCmdInstaller.ReadyMarkerFileName),
                "ready");

            SteamCmdInstallResult result = await SteamCmdInstaller.InstallAsync(root);

            Assert.True(result.Success, result.Message);
            Assert.Equal(executable, result.ExecutablePath);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateTempRoot()
    {
        string path = Path.Combine(
            Path.GetTempPath(),
            "zm-steamcmd-tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void CreateArchive(string path, params (string Name, string Content)[] entries)
    {
        using FileStream stream = File.Create(path);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Create);
        foreach ((string name, string content) in entries)
        {
            ZipArchiveEntry entry = archive.CreateEntry(name);
            using var writer = new StreamWriter(entry.Open());
            writer.Write(content);
        }
    }
}
