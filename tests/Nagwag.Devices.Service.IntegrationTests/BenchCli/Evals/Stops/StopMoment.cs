using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Stops;

/// <summary>
/// A person who presses the stop key for one program a test started, or closes its window, at whatever moment the test
/// picks, such as while the pretend Eye still starts and nothing but its own host is up.
/// </summary>
internal static class StopMoment
{
    /// <summary>The port the Eye listens on.</summary>
    private const int EyePort = 5100;

    /// <summary>What Windows calls Ctrl+Break, the one stop key it lets a program send to another.</summary>
    private const uint CtrlBreak = 1;

    /// <summary>How long an Eye may take to listen, and a tool to end.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    /// <summary>Waits until something listens on the Eye's port, which it does well before it is ready.</summary>
    public static async Task WaitUntilTheEyeListensAsync()
    {
        using var patience = new CancellationTokenSource(Patience);
        while (IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().All(at => at.Port != EyePort))
            await Task.Delay(TimeSpan.FromMilliseconds(5), patience.Token);
    }

    /// <summary>
    /// Has a program that is about to start take a stop key alone. On Windows the key goes to a whole group of
    /// programs, and the test's own would be among them.
    /// </summary>
    public static void Prepare(ProcessStartInfo start)
    {
        if (OperatingSystem.IsWindows()) start.CreateNewProcessGroup = true;
    }

    /// <summary>
    /// Presses a stop key for this program: Ctrl+Break on Windows, where a test can't send Ctrl+C, and Ctrl+C anywhere
    /// else.
    /// </summary>
    public static async Task PressAsync(Process program)
    {
        if (OperatingSystem.IsWindows())
        {
            PressCtrlBreak(program);
            return;
        }

        await SignalAsync(program, "INT");
    }

    /// <summary>
    /// Closes this program's window, or loses its SSH line: the hang-up a terminal sends as it goes. Windows has none.
    /// </summary>
    [UnsupportedOSPlatform("windows")]
    public static Task CloseWindowAsync(Process program) => SignalAsync(program, "HUP");

    /// <summary>Sends this program a signal by its name, as a person would with kill.</summary>
    private static async Task SignalAsync(Process program, string signal)
    {
        using var kill = Process.Start("kill", ["-s", signal, $"{program.Id}"]);
        using var patience = new CancellationTokenSource(Patience);
        await kill.WaitForExitAsync(patience.Token);
        Assert.That(kill.ExitCode, Is.Zero, "The stop was never sent.");
    }

    /// <summary>Ctrl+Break for this program's group.</summary>
    [SupportedOSPlatform("windows")]
    private static void PressCtrlBreak(Process program)
    {
        // Windows sends it through the console that both share, so with none there is no key to press.
        if (!GenerateConsoleCtrlEvent(CtrlBreak, (uint)program.Id))
            Assert.Ignore($"With no console here, no key can be sent: error {Marshal.GetLastPInvokeError()}.");
    }

    /// <summary>Windows' own way to press a stop key for a group of programs.</summary>
    [DllImport("kernel32.dll", SetLastError = true)]
    [SupportedOSPlatform("windows")]
    private static extern bool GenerateConsoleCtrlEvent(uint key, uint group);
}
