using System.Diagnostics;
using System.Reflection;

namespace ZomboidManager.Tests;

public class RconManagerTests
{
    [Fact]
    public async Task SendCommandWithTimeout_DoesNotWaitForeverForBusyGate()
    {
        using var manager = new RconManager();
        var gateField = typeof(RconManager).GetField(
            "_gate",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(gateField);
        var gate = (SemaphoreSlim)gateField.GetValue(manager)!;

        await gate.WaitAsync();
        try
        {
            var stopwatch = Stopwatch.StartNew();
            string result = await manager.SendCommandAsync(
                    "127.0.0.1",
                    27015,
                    "test-password",
                    "players",
                    TimeSpan.FromMilliseconds(150))
                .WaitAsync(TimeSpan.FromSeconds(2));
            stopwatch.Stop();

            Assert.Contains("Timed out", result);
            Assert.Equal(0, gate.CurrentCount);
            Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(2));
        }
        finally
        {
            gate.Release();
        }
    }
}
