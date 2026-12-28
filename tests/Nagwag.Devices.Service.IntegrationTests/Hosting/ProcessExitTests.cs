using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Nagwag.Devices.Service.FailingHost;
using Nagwag.Devices.Service.Hosting;

namespace Nagwag.Devices.Service.IntegrationTests.Hosting;

/// <summary>
/// The device service as a real process: when its camera's controller fails, or it can't have its port or one of its
/// settings, the program ends on its own with a failing exit code, and what it wrote names the failure, so whatever
/// runs it sees a fault and never a clean stop.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class ProcessExitTests
{
    /// <summary>How long the program may take to start, fail and end.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    /// <summary>
    /// An area, both pretend drivers and the pretend head, so a real one or no head left in the environment can't have
    /// the build refuse the start first.
    /// </summary>
    private static readonly string[] EveryStart =
    [
        "--Device:Area=front-yard", "--Composition:Camera=Pretend", "--Composition:Presence=Pretend",
        "--Composition:Head=Pretend"
    ];

    /// <summary>
    /// The program, put together as the real one is but on a board's flow that fails, ends with a non-zero exit code,
    /// and its error output names the flow's failure, so the code isn't another start's refusal.
    /// </summary>
    [Test]
    public async Task AControllerThatFails_EndsTheProgram_WithAFailingExitCode()
    {
        var ended = await RunToItsEndAsync(typeof(FailingEventFlow));

        Assert.Multiple(() =>
        {
            Assert.That(ended.Code, Is.Not.Zero);
            Assert.That(ended.Written, Does.Contain(FailingEventFlow.Failure));
        });
    }

    /// <summary>
    /// A setting refused while the service is still being built ends the program as any failed run does, in the
    /// service's own words and with its own code, never as a crash.
    /// </summary>
    [TestCase("Connection:Port=1023", "Connection:Port is outside its range: it may be from 1024 to 65535.")]
    [TestCase("Logging:Console:MaxQueueLength=0",
        "Logging:Console:MaxQueueLength is outside its range: it may be from 1 to 2500.")]
    [TestCase("Connection:Stray=1", "No setting takes Connection:Stray, so the device service did not start")]
    public async Task ASettingRefusedAsItIsBuilt_EndsTheProgram_AndNeverCrashesIt(string setting, string words)
    {
        var ended = await RunToItsEndAsync(typeof(DeviceRun), $"--{setting}");

        AssertFailedInItsOwnWords(ended, words);
    }

    /// <summary>
    /// A key pasted on the wrong line ends the program with the setting named, and nothing it wrote repeats the key.
    /// </summary>
    [TestCase("Photos:MaxAge")]
    [TestCase("Device:Id")]
    public async Task AKeyPastedInASetting_EndsTheProgram_AndIsNeverWritten(string setting)
    {
        const string pasted = "MADE-UP-KEY";

        var ended = await RunToItsEndAsync(typeof(DeviceRun), $"--{setting}={pasted}");

        AssertFailedInItsOwnWords(ended, setting);
        Assert.That(ended.Written, Does.Not.Contain(pasted).IgnoreCase);
    }

    /// <summary>A port already in use ends the program the same way, naming the address, and never hangs it.</summary>
    [Test]
    public async Task APortAlreadyInUse_EndsTheProgram_NamingIt()
    {
        using var taken = new TcpListener(IPAddress.Loopback, 5123);
        taken.Start();

        var ended = await RunToItsEndAsync(typeof(DeviceRun), "--Connection:Port=5123");

        AssertFailedInItsOwnWords(ended, "Failed to bind to address http://127.0.0.1:5123: address already in use");
    }

    /// <summary>The program ended by its own hand with these words, where .NET says it of a crash.</summary>
    private static void AssertFailedInItsOwnWords(Ended ended, string words) =>
        Assert.Multiple(() =>
        {
            Assert.That(ended.Code, Is.EqualTo(1));
            Assert.That(ended.Written, Does.Contain(words));
            Assert.That(ended.Written, Does.Not.Contain("Unhandled exception"));
        });

    /// <summary>
    /// Runs the program this type is in, through dotnet from where it was built beside the tests, with these arguments
    /// first, until it ends by itself. One that doesn't is killed and fails the test.
    /// </summary>
    private static async Task<Ended> RunToItsEndAsync(Type inTheProgram, params string[] args)
    {
        var path = inTheProgram.Assembly.Location;
        var start = new ProcessStartInfo("dotnet", [path, .. args, .. EveryStart])
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(path)!
        };
        using var program = Process.Start(start)!;
        var errors = program.StandardError.ReadToEndAsync();
        var output = program.StandardOutput.ReadToEndAsync();

        using var patience = new CancellationTokenSource(Patience);
        try
        {
            await program.WaitForExitAsync(patience.Token);
        }
        catch (OperationCanceledException)
        {
            program.Kill(entireProcessTree: true);
            Assert.Fail($"The program was still running after {Patience}, so its failure never ended it.");
        }

        return new Ended(program.ExitCode, $"{await output}{await errors}");
    }

    /// <summary>The code a program ended with, and all it wrote.</summary>
    private sealed record Ended(int Code, string Written);
}
