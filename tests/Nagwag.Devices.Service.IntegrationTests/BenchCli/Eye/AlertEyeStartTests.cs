using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Nagwag.Bench.AlertEye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Stops;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

/// <summary>The program that holds an Eye in an alert, as a real process a person starts and stops.</summary>
[Category("Integration")]
[NonParallelizable]
public class AlertEyeStartTests
{
    /// <summary>The port every Eye listens on.</summary>
    private const int EyePort = 5100;

    /// <summary>How long the program may take to start an Eye, and to end.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    /// <summary>
    /// It says first that all of it is pretend and that no siren exists, stays until the person stops it, and ends well
    /// then.
    /// </summary>
    [Test]
    public async Task ItSaysThatAllIsPretend_AndStaysUntilItIsStopped()
    {
        using var program = Start();
        using var patience = new CancellationTokenSource(Patience);
        try
        {
            var said = await ReadUntilReadyAsync(program.StandardOutput, patience.Token);
            Assert.That(said[0], Does.StartWith("Starting a pretend Eye with an alert on. All of it is pretend"));
            Assert.That(said[..^1], Has.Some.Contains("No siren exists here"));
            Assert.That(said[^1], Does.StartWith("Ready, facing pan -17, tilt 0."));

            await StopMoment.PressAsync(program);
            var rest = await program.StandardOutput.ReadToEndAsync(patience.Token);
            await program.WaitForExitAsync(patience.Token);

            Assert.That(rest, Does.Contain("You stopped the pretend Eye. Orders its head got: 0."));
            Assert.That(program.ExitCode, Is.Zero);
        }
        finally
        {
            End(program);
        }
    }

    /// <summary>
    /// With the port taken, by a tunnel to the real Eye or another pretend one, it says so in plain words and ends.
    /// </summary>
    [Test]
    public async Task WithThePortTaken_ItSaysSo_AndEnds()
    {
        using var taken = new TcpListener(IPAddress.Loopback, EyePort);
        taken.Start();
        using var program = Start();
        using var patience = new CancellationTokenSource(Patience);
        try
        {
            var output = program.StandardOutput.ReadToEndAsync(patience.Token);
            var errors = await program.StandardError.ReadToEndAsync(patience.Token);
            await program.WaitForExitAsync(patience.Token);

            Assert.Multiple(() =>
            {
                Assert.That(errors, Does.Contain("Port 5100 is taken: close your service or tunnel."));
                Assert.That(errors, Does.Not.Contain("   at "), "a stack trace");
                Assert.That(program.ExitCode, Is.EqualTo(1));
            });
            Assert.That(await output, Does.Not.Contain("Ready"));
        }
        finally
        {
            End(program);
        }
    }

    /// <summary>Starts the program built beside these tests, so that a stop key can reach it alone.</summary>
    private static Process Start()
    {
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };
        start.ArgumentList.Add(typeof(AlertRun).Assembly.Location);
        StopMoment.Prepare(start);
        return Process.Start(start)!;
    }

    /// <summary>Its lines up to the one that says the Eye is ready, or up to its end when that never comes.</summary>
    private static async Task<List<string>> ReadUntilReadyAsync(StreamReader output, CancellationToken patience)
    {
        List<string> said = [];
        while (await output.ReadLineAsync(patience) is { } line)
        {
            said.Add(line);
            if (line.StartsWith("Ready", StringComparison.Ordinal))
                break;
        }

        return said;
    }

    /// <summary>Leaves nothing of it behind, however the test ended.</summary>
    private static void End(Process program)
    {
        if (!program.HasExited) program.Kill(entireProcessTree: true);
    }
}
