using System.Diagnostics;
using System.Net;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Stops;

namespace Nagwag.Devices.Service.IntegrationTests.Hosting;

/// <summary>
/// The device service as a real process whose window is closed, or whose SSH line is lost: it stops in good order and
/// ends with a clean exit code, and never by the signal itself.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class ClosedWindowTests
{
    /// <summary>The service's own address, which its settings name.</summary>
    private const string Address = "http://127.0.0.1:5100/mcp";

    /// <summary>How long the program may take to let a call in, and then to end.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    /// <summary>
    /// The built service with pretend parts, let in its first call and then told that its window was closed, ends by
    /// itself with exit code 0 and says that it is shutting down.
    /// </summary>
    [Test]
    public async Task AClosedWindow_StopsTheServiceInGoodOrder()
    {
        // Ignoring ends the test already; the return tells the compiler so.
        if (OperatingSystem.IsWindows())
        {
            Assert.Ignore("Windows ends a program whose window closes, whatever it answers, so this runs elsewhere.");
            return;
        }

        using var program = Process.Start(Service("--Device:Area=front-yard", "--Composition:Camera=Pretend",
            "--Composition:Presence=Pretend"))!;
        var errors = program.StandardError.ReadToEndAsync();
        var output = program.StandardOutput.ReadToEndAsync();

        using var patience = new CancellationTokenSource(Patience);
        try
        {
            // A stop during the start is a failed start, with another exit code, so the window closes only after it.
            await UntilACallIsLetInAsync(program, patience.Token);
            await StopMoment.CloseWindowAsync(program);
            await program.WaitForExitAsync(patience.Token);
        }
        catch (OperationCanceledException)
        {
            program.Kill(entireProcessTree: true);
            Assert.Fail($"The service was not started and stopped within {Patience}: {await output}{await errors}");
        }

        var written = $"{await output}{await errors}";
        Assert.Multiple(() =>
        {
            Assert.That(program.ExitCode, Is.Zero, written);
            Assert.That(written, Does.Contain("Application is shutting down..."));
        });
    }

    /// <summary>Asks the service until its gate no longer turns a call away, or until it has ended.</summary>
    private static async Task UntilACallIsLetInAsync(Process program, CancellationToken cancellationToken)
    {
        using var client = new HttpClient();
        while (!program.HasExited && !await IsLetInAsync(client, cancellationToken))
            await Task.Delay(TimeSpan.FromMilliseconds(50), cancellationToken);
    }

    /// <summary>
    /// Whether the service lets a call in now: before its start is over nothing listens, or the gate says 503.
    /// </summary>
    private static async Task<bool> IsLetInAsync(HttpClient client, CancellationToken cancellationToken)
    {
        try
        {
            using var answer = await client.GetAsync(Address, HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            return answer.StatusCode != HttpStatusCode.ServiceUnavailable;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }

    /// <summary>
    /// The service itself started through dotnet from where it was built beside the tests, with these arguments, its
    /// output read by the test.
    /// </summary>
    private static ProcessStartInfo Service(params string[] args)
    {
        var service = typeof(DeviceHost).Assembly.Location;
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(service)!
        };
        start.ArgumentList.Add(service);
        foreach (var arg in args)
            start.ArgumentList.Add(arg);
        return start;
    }
}
