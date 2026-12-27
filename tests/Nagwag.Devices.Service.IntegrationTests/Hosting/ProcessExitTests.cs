using System.Diagnostics;
using Nagwag.Devices.Service.FailingHost;

namespace Nagwag.Devices.Service.IntegrationTests.Hosting;

/// <summary>
/// The device service as a real process: when its camera's controller fails, the program ends on its own with a
/// failing exit code, and what it wrote names the failure, so whatever runs it sees a fault and never a clean stop.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class ProcessExitTests
{
    /// <summary>How long the program may take to start, fail and end.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    /// <summary>
    /// The program, put together as the real one is but on a board's flow that fails, ends with a non-zero exit code,
    /// and its error output names the flow's failure, so the code isn't another start's refusal.
    /// </summary>
    [Test]
    public async Task AControllerThatFails_EndsTheProgram_WithAFailingExitCode()
    {
        // Both drivers and the head are named, so a real one or no head left in the environment can't have the build
        // refuse the start first.
        using var program = Process.Start(FailingHost("--Device:Area=front-yard", "--Composition:Camera=Pretend",
            "--Composition:Presence=Pretend", "--Composition:Head=Pretend"))!;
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
            Assert.Fail($"The program was still running after {Patience}, so its controller's failure never ended it.");
        }

        var written = $"{await output}{await errors}";
        Assert.Multiple(() =>
        {
            Assert.That(program.ExitCode, Is.Not.Zero);
            Assert.That(written, Does.Contain(FailingEventFlow.Failure));
        });
    }

    /// <summary>
    /// The failing host started through dotnet from where it was built beside the tests, with these arguments, its
    /// output read by the test.
    /// </summary>
    private static ProcessStartInfo FailingHost(params string[] args)
    {
        var host = typeof(FailingEventFlow).Assembly.Location;
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(host)!
        };
        start.ArgumentList.Add(host);
        foreach (var arg in args)
            start.ArgumentList.Add(arg);
        return start;
    }
}
