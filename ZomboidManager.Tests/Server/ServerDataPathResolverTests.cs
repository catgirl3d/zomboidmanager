namespace ZomboidManager.Tests;

public class ServerDataPathResolverTests
{
    private static AppConfig Config(
        string serverPath = "",
        string dataPath = "",
        string userPath = "",
        string lastIni = "") => new()
        {
            ServerPath = serverPath,
            ZomboidDataPath = dataPath,
            ZomboidUserPath = userPath,
            LastIniFilePath = lastIni
        };

    private static Func<string, bool> Existing(params string[] paths)
    {
        HashSet<string> set = new(paths, StringComparer.OrdinalIgnoreCase);
        return path => set.Contains(path);
    }

    [Fact]
    public void ResolveRuntime_PrefersActualJavaCachedirOverExplicitConfig()
    {
        AppConfig config = Config(@"C:\srv", @"C:\configured");
        const string commandLine =
            "\"C:\\srv\\jre64\\bin\\java.exe\" -cachedir=C:\\srv\\Zomboid -servername test";

        ServerDataPathResolution result = ServerDataPathResolver.ResolveRuntime(
            config,
            @"C:\srv\Start-Server.bat",
            commandLine,
            Existing(@"C:\configured", @"C:\srv\Zomboid"));

        Assert.Equal(@"C:\srv\Zomboid", result.DataPath);
        Assert.Equal(ServerDataPathSource.ActualCachedir, result.Source);
        Assert.True(result.IsRuntimeAuthoritative);
    }

    [Fact]
    public void ResolveRuntime_UsesExplicitDataPathWhenLaunchPathIsUnknown()
    {
        AppConfig config = Config(@"C:\srv", @"C:\configured");

        ServerDataPathResolution result = ServerDataPathResolver.ResolveRuntime(
            config,
            null,
            null,
            Existing(@"C:\configured"));

        Assert.Equal(@"C:\configured", result.DataPath);
        Assert.Equal(ServerDataPathSource.ExplicitDataPath, result.Source);
        Assert.False(result.IsRuntimeAuthoritative);
    }

    [Fact]
    public void ResolveRuntime_ExpandsBatCachedirRelativeToBatFolder()
    {
        const string batText =
            "\"%~dp0jre64\\bin\\java.exe\" -cachedir=\"%~dp0Zomboid\" -servername test";

        string? result = ServerDataPathResolver.TryGetCachedirFromBatText(
            batText,
            @"C:\games\zomboid\PZ-Server-Portable\Start-Server.bat");

        Assert.Equal(@"C:\games\zomboid\PZ-Server-Portable\Zomboid", result);
    }

    [Fact]
    public void ResolveRuntime_InfersDataRootFromLastIniFile()
    {
        AppConfig config = Config(
            @"C:\games\zomboid\PZ-Server-Portable",
            lastIni: @"C:\games\zomboid\PZ-Server-Portable\Zomboid\Server\777-Copy-Copy.ini");

        ServerDataPathResolution result = ServerDataPathResolver.ResolveRuntime(
            config,
            null,
            null,
            Existing(@"C:\games\zomboid\PZ-Server-Portable\Zomboid"));

        Assert.Equal(@"C:\games\zomboid\PZ-Server-Portable\Zomboid", result.DataPath);
        Assert.Equal(ServerDataPathSource.LastIniFile, result.Source);
    }

    [Fact]
    public void ResolveRuntime_UsesPortableZomboidFolderUnderServerPath()
    {
        AppConfig config = Config(@"C:\games\zomboid\PZ-Server-Portable");

        ServerDataPathResolution result = ServerDataPathResolver.ResolveRuntime(
            config,
            null,
            null,
            Existing(@"C:\games\zomboid\PZ-Server-Portable\Zomboid"));

        Assert.Equal(@"C:\games\zomboid\PZ-Server-Portable\Zomboid", result.DataPath);
        Assert.Equal(ServerDataPathSource.PortableServerPath, result.Source);
    }

    [Fact]
    public void ResolveRuntime_FallsBackToUserProfileZomboid()
    {
        AppConfig config = Config();
        string expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Zomboid");

        ServerDataPathResolution result = ServerDataPathResolver.ResolveRuntime(
            config,
            null,
            null,
            Existing(expected));

        Assert.Equal(expected, result.DataPath);
        Assert.Equal(ServerDataPathSource.UserProfile, result.Source);
    }

    [Fact]
    public void ResolveRuntime_DoesNotDuplicateCandidateRoots()
    {
        const string root = @"C:\games\zomboid\PZ-Server-Portable\Zomboid";
        AppConfig config = Config(
            @"C:\games\zomboid\PZ-Server-Portable",
            root,
            root);

        ServerDataPathResolution result = ServerDataPathResolver.ResolveRuntime(
            config,
            null,
            null,
            Existing(root));

        Assert.Single(result.Candidates, candidate =>
            string.Equals(candidate, root, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ResolveConfigured_KeepsExplicitPathEvenWhenRuntimePathDiffers()
    {
        AppConfig config = Config(
            @"C:\games\zomboid\PZ-Server-Portable",
            @"C:\explicit",
            lastIni: @"C:\games\zomboid\PZ-Server-Portable\Zomboid\Server\777.ini");

        ServerDataPathResolution result = ServerDataPathResolver.ResolveConfigured(
            config,
            Existing(@"C:\explicit", @"C:\games\zomboid\PZ-Server-Portable\Zomboid"));

        Assert.Equal(@"C:\explicit", result.DataPath);
        Assert.Equal(ServerDataPathSource.ExplicitDataPath, result.Source);
    }

    [Fact]
    public void ResolveConfigured_PrefersSelectedIniOverLegacyUserPath()
    {
        AppConfig config = Config(
            @"C:\games\zomboid\PZ-Server-Portable",
            userPath: @"C:\Users\user\Zomboid",
            lastIni: @"C:\games\zomboid\PZ-Server-Portable\Zomboid\Server\777.ini");

        ServerDataPathResolution result = ServerDataPathResolver.ResolveConfigured(
            config,
            Existing(@"C:\Users\user\Zomboid", @"C:\games\zomboid\PZ-Server-Portable\Zomboid"));

        Assert.Equal(@"C:\games\zomboid\PZ-Server-Portable\Zomboid", result.DataPath);
        Assert.Equal(ServerDataPathSource.LastIniFile, result.Source);
    }

    [Fact]
    public void ResolveConfigured_KeepsExplicitPathWhenDirectoryIsMissing()
    {
        AppConfig config = Config(
            @"C:\games\zomboid\PZ-Server-Portable",
            @"E:\PZ\Zomboid",
            lastIni: @"C:\games\zomboid\PZ-Server-Portable\Zomboid\Server\777.ini");

        ServerDataPathResolution result = ServerDataPathResolver.ResolveConfigured(
            config,
            Existing(@"C:\games\zomboid\PZ-Server-Portable\Zomboid"));

        Assert.Equal(@"E:\PZ\Zomboid", result.DataPath);
        Assert.Equal(ServerDataPathSource.ExplicitDataPath, result.Source);
    }

    [Fact]
    public void TryGetCachedirFromCommandLine_HandlesQuotedPathWithSpaces()
    {
        const string commandLine =
            "\"C:\\Program Files\\Java\\bin\\java.exe\" -cachedir=\"C:\\Games\\My PZ\\Zomboid\" -servername test";

        string? result = ServerDataPathResolver.TryGetCachedirFromCommandLine(commandLine);

        Assert.Equal(@"C:\Games\My PZ\Zomboid", result);
    }

    [Fact]
    public void TryGetCachedirFromBatText_ReturnsNullForUnresolvedVariables()
    {
        const string batText =
            "\"%~dp0jre64\\bin\\java.exe\" -cachedir=\"%SOME_VAR%\\Zomboid\" -servername test";

        string? result = ServerDataPathResolver.TryGetCachedirFromBatText(
            batText,
            @"C:\games\zomboid\PZ-Server-Portable\Start-Server.bat");

        Assert.Null(result);
    }
}
