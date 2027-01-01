using System.Net;
using System.Net.Sockets;
using Nagwag.Bench.Cli.Launching.Alone;
using Nagwag.Bench.Testing;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;

/// <summary>
/// A second window for the same Eye says that one is open and ends, and one that was killed keeps nobody out. No Eye
/// answers here, so what a start that gets past it says is that the Eye isn't on.
/// </summary>
[Category("Integration")]
[Platform("Win")]
public sealed class SecondWindowTests
{
    private const string OneIsOpen = "Your Eye is already open in another window, and that one keeps watch.";
    private const string NotOn = "Your Eye isn't on.";

    /// <summary>A chat ends with the sentence. A single question doesn't watch, so it goes on.</summary>
    [TestCase(null, OneIsOpen, NotOn)]
    [TestCase("Is it light?", NotOn, OneIsOpen)]
    public async Task WhileOneIsOpen_OnlyAChatIsTurnedAway(string? question, string said, string notSaid)
    {
        using var program = new ChatProgram();
        var start = program.Prepare();
        start.Environment[ChatProgram.KeyVariable] = ChatProgram.StandInKey;
        if (question is not null) start.ArgumentList.Add(question);
        using var first = OnlyWindow.Take(program.Folder, new Uri(start.Environment[ChatProgram.EyeAddressVariable]!));

        var written = await ChatProgram.RunToItsStopAsync(start);

        Assert.That(written, Does.Contain(said).And.Not.Contain(notSaid));
    }

    /// <summary>A window that is killed while it starts lets go of the Eye.</summary>
    [Test]
    public async Task AWindowThatWasKilled_KeepsNobodyOut()
    {
        using var program = new ChatProgram();
        // It takes the program's call and never answers, so that one stays open.
        using var silent = new TcpListener(IPAddress.Loopback, 0);
        silent.Start();
        var eye = new Uri($"http://127.0.0.1:{((IPEndPoint)silent.LocalEndpoint).Port}/mcp");
        var start = program.Prepare();
        start.Environment[ChatProgram.KeyVariable] = ChatProgram.StandInKey;
        start.Environment[ChatProgram.EyeAddressVariable] = eye.ToString();

        using var killed = BenchProgram.Start(start);
        // Its call comes after it took the Eye.
        using var call = await silent.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(60));
        var whileOpen = IsTaken();
        killed.Kill(entireProcessTree: true);
        await killed.WaitForExitAsync();

        Assert.That((whileOpen, IsTaken()), Is.EqualTo((true, false)));

        bool IsTaken()
        {
            using var window = OnlyWindow.Take(program.Folder, eye);
            return window.IsSecond;
        }
    }
}
