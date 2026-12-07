namespace ZomboidManager.Tests;

public class ServerProcessOwnershipTests
{
    private const string ServerDir = @"C:\PZ-Server";
    private const string BatPath = @"C:\PZ-Server\StartServer64.bat";

    [Fact]
    public void IsOwnedByThisServer_MatchesImageUnderServerDirectory()
    {
        Assert.True(ServerProcessManager.IsOwnedByThisServer(
            @"C:\PZ-Server\jre64\bin\java.exe",
            null,
            null,
            ServerDir,
            BatPath));
    }

    [Fact]
    public void IsOwnedByThisServer_RejectsForeignPzServer()
    {
        Assert.False(ServerProcessManager.IsOwnedByThisServer(
            @"C:\PZ-Second\jre64\bin\java.exe",
            @"java -cp C:\PZ-Second zombie.network.GameServer",
            @"C:\PZ-Second\jre64\bin\java.exe",
            ServerDir,
            BatPath));
    }

    [Fact]
    public void IsOwnedByThisServer_RejectsSiblingDirectoryWithSharedPrefix()
    {
        Assert.False(ServerProcessManager.IsOwnedByThisServer(
            @"C:\PZ-Server-2\jre64\bin\java.exe",
            null,
            null,
            ServerDir,
            BatPath));
    }

    [Fact]
    public void IsOwnedByThisServer_RejectsSiblingServerInCommandLine()
    {
        Assert.False(ServerProcessManager.IsOwnedByThisServer(
            null,
            @"java -cp C:\PZ-Server-2 zombie.network.GameServer",
            null,
            ServerDir,
            BatPath));
    }

    [Fact]
    public void IsOwnedByThisServer_MatchesImageUnderBatDirectory()
    {
        Assert.True(ServerProcessManager.IsOwnedByThisServer(
            @"C:\PZ-Launcher\jre64\bin\java.exe",
            null,
            null,
            null,
            @"C:\PZ-Launcher\StartServer64.bat"));
    }

    [Fact]
    public void IsOwnedByThisServer_MatchesConfiguredBatInCommandLine()
    {
        Assert.True(ServerProcessManager.IsOwnedByThisServer(
            null,
            @"cmd.exe /c C:\PZ-Server\StartServer64.bat",
            null,
            ServerDir,
            BatPath));
    }

    [Fact]
    public void IsOwnedByThisServer_RejectsForeignBatInCommandLine()
    {
        Assert.False(ServerProcessManager.IsOwnedByThisServer(
            null,
            @"cmd.exe /c C:\PZ-Second\StartServer64.bat",
            null,
            ServerDir,
            BatPath));
    }

    [Fact]
    public void IsOwnedByThisServer_WithoutContextOwnsNothing()
    {
        Assert.False(ServerProcessManager.IsOwnedByThisServer(
            @"C:\PZ-Server\jre64\bin\java.exe",
            @"java -cp C:\PZ-Server zombie.network.GameServer",
            null,
            null,
            null));
    }

    [Fact]
    public void IsOwnedByThisServer_RejectsPartialBatNameInsideForeignPath()
    {
        Assert.False(ServerProcessManager.IsOwnedByThisServer(
            null,
            @"cmd.exe /c C:\Other\MyStartServer64.bat",
            null,
            null,
            "StartServer64.bat"));
    }

    [Fact]
    public void SetServerContext_NewFolderWithoutLauncherDropsOldBat()
    {
        var manager = new ServerProcessManager();
        manager.SetServerContext(@"C:\PZ-Old", "StartServer64.bat");
        Assert.Equal(@"C:\PZ-Old\StartServer64.bat", manager.ConfiguredContext.StartBatPath);

        manager.SetServerContext(@"C:\PZ-New", "");
        Assert.Equal(@"C:\PZ-New", manager.ConfiguredContext.ServerDirectory);
        Assert.Null(manager.ConfiguredContext.StartBatPath);
    }

    [Fact]
    public void SetServerContext_EmptyPathsClearPreviousContext()
    {
        var manager = new ServerProcessManager();
        manager.SetServerContext(@"C:\PZ-Old", @"C:\PZ-Old\StartServer64.bat");

        manager.SetServerContext("", "");
        Assert.Null(manager.ConfiguredContext.ServerDirectory);
        Assert.Null(manager.ConfiguredContext.StartBatPath);
    }

    [Fact]
    public void IsOurServerConsoleCommandLine_MatchesConfiguredBat()
    {
        Assert.True(ServerProcessManager.IsOurServerConsoleCommandLine(
            @"cmd.exe /c C:\PZ-Server\StartServer64.bat",
            BatPath,
            ServerDir));
    }

    [Fact]
    public void IsOurServerConsoleCommandLine_RejectsForeignStartServer()
    {
        Assert.False(ServerProcessManager.IsOurServerConsoleCommandLine(
            @"cmd.exe /c C:\PZ-Second\StartServer64.bat",
            BatPath,
            ServerDir));
    }

    [Fact]
    public void IsOurServerConsoleCommandLine_RejectsSiblingDirectory()
    {
        Assert.False(ServerProcessManager.IsOurServerConsoleCommandLine(
            @"cmd.exe /c C:\PZ-Server-2\StartServer64.bat",
            BatPath,
            ServerDir));
    }

    [Fact]
    public void IsOurServerConsoleCommandLine_WithoutContextMatchesNothing()
    {
        Assert.False(ServerProcessManager.IsOurServerConsoleCommandLine(
            @"cmd.exe /c StartServer64.bat",
            null,
            null));
    }

    [Fact]
    public void IsOurServerConsoleCommandLine_RejectsPartialBatNameInsideForeignPath()
    {
        Assert.False(ServerProcessManager.IsOurServerConsoleCommandLine(
            @"cmd.exe /c C:\Other\MyStartServer64.bat",
            "StartServer64.bat",
            null));
    }
}
