namespace ZomboidManager.Tests;

public class ModUpdateRestartFlowTests
{
    [Fact]
    public async Task IsActive_IsTrueWhileTheFirstWarningRconCallIsPending()
    {
        var flow = new ModUpdateRestartFlow();
        var gate = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        Task run = flow.RunAsync(
            new ModUpdateAutoRestartConfig { Enabled = true, WarnMinutesBefore = 0 },
            Array.Empty<string>(),
            countdownOverride: null,
            skipCountdown: true,
            sendRconAsync: _ => gate.Task,
            getPlayerCountAsync: () => Task.FromResult(0),
            runCleanSaveQuitStartAsync: _ => Task.CompletedTask,
            log: _ => { });

        Assert.False(run.IsCompleted);
        Assert.True(flow.IsActive);

        gate.SetException(new InvalidOperationException("test abort"));
        await run;
        Assert.False(flow.IsActive);
    }
}
