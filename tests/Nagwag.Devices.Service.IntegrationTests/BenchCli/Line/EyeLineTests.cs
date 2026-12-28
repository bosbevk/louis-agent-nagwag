using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Nagwag.Bench.Cli.Reaching;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Line;

/// <summary>
/// The chat's own line to the Eye, with a stand-in for ssh on a port of the test's own: an open line is used and left,
/// one it opens ends with it, however it ends, and a try that fails says which way.
/// </summary>
[Category("Integration")]
public sealed class EyeLineTests
{
    private int _port;

    private Uri Eye => new($"http://127.0.0.1:{_port}/mcp");

    private static string Ssh => Path.Combine(AppContext.BaseDirectory,
        OperatingSystem.IsWindows() ? "Nagwag.Bench.ScriptedSsh.exe" : "Nagwag.Bench.ScriptedSsh");

    [SetUp]
    public void TakeAFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        _port = ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    /// <summary>Nothing is started, so nothing is ended: what answered before still answers after.</summary>
    [Test]
    public async Task ALineThatIsOpen_IsUsed_AndLeftAlone()
    {
        using var theirs = new TcpListener(IPAddress.Loopback, _port);
        theirs.Start();

        await using (var line = Line("refuses-the-key"))
            Assert.That(await line.OpenAsync(), Is.EqualTo(LineOutcome.AlreadyOpen));

        using var caller = new TcpClient();
        await caller.ConnectAsync(IPAddress.Loopback, _port);
        Assert.That(caller.Connected, Is.True);
    }

    [Test]
    public async Task WithNoLine_ItOpensOne_AndEndsItWithItself()
    {
        Process ssh;
        await using (var line = Line("opens"))
        {
            Assert.That(await line.OpenAsync(), Is.EqualTo(LineOutcome.Opened));
            ssh = await FindSshAsync();
            Assert.That(ssh.HasExited, Is.False);
        }

        using (ssh)
            Assert.That(ssh.WaitForExit(TimeSpan.FromSeconds(10)), Is.True);
    }

    [TestCase("refuses-the-key", nameof(LineOutcome.KeyRefused))]
    [TestCase("unknown-host", nameof(LineOutcome.HostKeyUnknown))]
    [TestCase("port-taken", nameof(LineOutcome.PortTaken))]
    [TestCase("away", nameof(LineOutcome.NotReached))]
    public async Task SshThatGivesUp_IsToldApart(string host, string outcome)
    {
        await using var line = Line(host);

        Assert.That($"{await line.OpenAsync()}", Is.EqualTo(outcome));
    }

    /// <summary>Its wait is bounded, and the program that hung is gone once it gave up.</summary>
    [Test]
    public async Task SshThatHangs_IsGivenUpOn_AndEnded()
    {
        var before = CountStandIns();
        await using var line = Line("hangs", TimeSpan.FromSeconds(2));

        var outcome = await line.OpenAsync().WaitAsync(TimeSpan.FromSeconds(30));

        Assert.That(outcome, Is.EqualTo(LineOutcome.NotReached));
        Assert.That(CountStandIns(), Is.EqualTo(before));
    }

    /// <summary>Ctrl+C while the line is being opened ends the wait at once, and its ssh with it.</summary>
    [Test]
    public async Task SshThatIsStoppedOn_IsEndedAtOnce()
    {
        var before = CountStandIns();
        await using var line = Line("hangs");
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(1));

        Assert.That(async () => await line.OpenAsync(stop.Token).WaitAsync(TimeSpan.FromSeconds(15)),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(CountStandIns(), Is.EqualTo(before));
    }

    [Test]
    public async Task AnSshThatIsntThere_IsSaidSo()
    {
        var options = new EyeLineOptions { Host = "opens" };
        await using var line = new EyeLine(Eye, options, Path.Combine(AppContext.BaseDirectory, "no-such-ssh"));

        Assert.That(await line.OpenAsync(), Is.EqualTo(LineOutcome.NoSsh));
    }

    /// <summary>Only an address on this computer is forwarded, and a blank host asks for no line.</summary>
    [TestCase("http://192.0.2.1:5100/mcp", "opens")]
    [TestCase("https://eye.example/mcp", "opens")]
    [TestCase("http://127.0.0.1:1/mcp", "")]
    public async Task NoLine_IsWanted(string address, string host)
    {
        await using var line = new EyeLine(new Uri(address), new EyeLineOptions { Host = host }, Ssh);

        Assert.That(await line.OpenAsync(), Is.EqualTo(LineOutcome.NotWanted));
    }

    /// <summary>What ssh wrote goes to the log, with nothing in it that drives a screen.</summary>
    [Test]
    public async Task WhatSshSaid_GoesToTheLog_Cleaned()
    {
        var log = new KeptLog();
        await using var line = Line("away");
        await line.OpenAsync();

        line.Report(log);

        Assert.That(log.Lines, Has.Some.Contains("Connection timed out"));
        // Character by character: a search by the computer's language takes a control character for nothing at all.
        Assert.That(log.Lines.SelectMany(said => said), Has.None.EqualTo('\u001b'));
    }

    [Test]
    public async Task ALineThatDrops_IsOpenedAgain()
    {
        await using var line = Line("opens");
        await line.OpenAsync();
        using var first = await FindSshAsync();
        line.Keep();

        first.Kill();

        using var second = await FindSshAsync(besides: first.Id);
        Assert.That(second.Id, Is.Not.EqualTo(first.Id));
    }

    /// <summary>A crash runs no code of ours, so it is the system that has to end the line.</summary>
    [Test]
    [Platform("Win", Reason = "Only Windows' ssh is ever started by the program.")]
    public async Task AProgramThatIsKilled_TakesItsLineWithIt()
    {
        var start = new ProcessStartInfo(Ssh, ["holds", $"{_port}"]) { RedirectStandardOutput = true };
        using var chat = Process.Start(start)!;
        Process ssh;
        try
        {
            var said = await chat.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(30));
            Assert.That(said, Is.EqualTo(nameof(LineOutcome.Opened)));
            ssh = await FindSshAsync();
        }
        finally
        {
            chat.Kill();
        }

        using (ssh)
            Assert.That(ssh.WaitForExit(TimeSpan.FromSeconds(10)), Is.True);
    }

    private EyeLine Line(string host, TimeSpan? patience = null)
    {
        var options = new EyeLineOptions
        {
            Host = host,
            Patience = patience ?? TimeSpan.FromSeconds(30),
            RetryAfter = TimeSpan.FromMilliseconds(100),
            RetryAtMost = TimeSpan.FromMilliseconds(200)
        };
        return new EyeLine(Eye, options, Ssh);
    }

    /// <summary>The stand-in that answers on the port now, waited for. It tells each caller which it is.</summary>
    private async Task<Process> FindSshAsync(int besides = 0)
    {
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        while (true)
        {
            try
            {
                using var caller = new TcpClient();
                await caller.ConnectAsync(IPAddress.Loopback, _port, patience.Token);
                using var reader = new StreamReader(caller.GetStream());
                if (int.TryParse(await reader.ReadLineAsync(patience.Token), out var id) && id != besides)
                    return Process.GetProcessById(id);
            }
            catch (Exception notYet) when (notYet is SocketException or IOException or ArgumentException)
            {
                await Task.Delay(100, patience.Token);
            }
        }
    }

    private static int CountStandIns()
    {
        var stand = Process.GetProcessesByName("Nagwag.Bench.ScriptedSsh");
        foreach (var one in stand)
            one.Dispose();
        return stand.Length;
    }
}
