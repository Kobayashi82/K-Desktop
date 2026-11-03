using System.Diagnostics;
using System.Reflection;
using KDesktop.Core.Assistant;
using KDesktop.Core.Assistant.Pipe;

namespace KDesktop.Assistant.Tests;

/// <summary>Stage 1.3: the assistant process comes back when it dies, and stays off when stopped.</summary>
public class SupervisorTests
{
    private static string Exe { get; } = Path.GetFullPath(typeof(SupervisorTests).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "KDesktopExe").Value!);

    private static WelcomeMessage Welcome() => new("es", "dark", false);

    private static string UniquePipe() => "KDesktop.Assistant.Test." + Guid.NewGuid().ToString("N")[..12];

    private static Process? StartPlain(string exe, string args) =>
        Process.Start(new ProcessStartInfo(exe, args + " --allow-elevated") { UseShellExecute = false });

    private static async Task Until(Func<bool> condition, int seconds = 25)
    {
        var limit = DateTime.UtcNow.AddSeconds(seconds);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < limit, "No ha pasado a tiempo");
            await Task.Delay(100);
        }
    }

    [Fact]
    public async Task KillingItBringsItBackAndStoppingLeavesItOff()
    {
        await using var supervisor = new AssistantSupervisor(Welcome, StartPlain, UniquePipe(), executable: Exe);
        supervisor.Start();
        await Until(() => supervisor.IsRunning);
        var first = supervisor.ProcessId;
        Assert.NotEqual(0, first);

        Process.GetProcessById(first).Kill();
        await Until(() => supervisor.IsRunning && supervisor.ProcessId != first && supervisor.ProcessId != 0);
        var second = supervisor.ProcessId;

        await supervisor.StopAsync();
        Assert.Equal(AssistantProcessState.Off, supervisor.State);
        Assert.Equal(0, supervisor.ProcessId);
        await Task.Delay(1500);
        Assert.Throws<ArgumentException>(() => Process.GetProcessById(second)); // closed, and nobody started another
    }

    [Fact]
    public async Task AProcessThatKeepsFallingIsStartedAgainAfterAWait()
    {
        // A process that dies at once: it is launched again, waiting longer each time (1 s, 2 s…).
        var launches = 0;
        Process? Crashing(string exe, string args)
        {
            Interlocked.Increment(ref launches);
            return Process.Start(new ProcessStartInfo("cmd.exe", "/c exit 3") { UseShellExecute = false, CreateNoWindow = true });
        }

        await using var supervisor = new AssistantSupervisor(Welcome, Crashing, UniquePipe(), executable: Exe);
        var restarting = false;
        supervisor.StateChanged += state => restarting |= state == AssistantProcessState.Restarting;
        supervisor.Start();
        await Until(() => Volatile.Read(ref launches) >= 3, 15);
        Assert.True(restarting);
        Assert.False(supervisor.IsRunning);
    }

    [Fact]
    public async Task ItSendsWhatKDesktopSays()
    {
        await using var supervisor = new AssistantSupervisor(Welcome, StartPlain, UniquePipe(), executable: Exe);
        supervisor.Start();
        await Until(() => supervisor.IsRunning);
        Assert.True(supervisor.Send(new PauseMessage(true)));
        await supervisor.StopAsync();
        Assert.False(supervisor.Send(new PauseMessage(false)));
    }
}
