using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using LouisAgent.Core.Agent.Toolsets;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli;

/// <summary>
/// The bench's command line as a real process, started the way a person starts it, with no model to reach and no key
/// of anyone's.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class BenchStartTests
{
    /// <summary>The settings a machine may hold for a real run, by how their variables start.</summary>
    private static readonly string[] SettingPrefixes = ["Agent__", "Llm__", "McpServers__"];

    /// <summary>How long the program may take to start, find no Eye and end.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    private string _logs = string.Empty;

    /// <summary>A folder of its own for the program's logs.</summary>
    [SetUp]
    public void NameTheLogs() => _logs = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    /// <summary>The logs go once the test is done.</summary>
    [TearDown]
    public void RemoveTheLogs()
    {
        if (Directory.Exists(_logs))
            Directory.Delete(_logs, recursive: true);
    }

    /// <summary>
    /// With nothing at the Eye's address the program stops by itself, saying so. A program that didn't ask for the
    /// Eye's tools by name would open a chat without them instead, and end well once its input closed.
    /// </summary>
    [Test]
    public async Task WithNoEyeToReach_TheProgram_Stops_BeforeAnyChat()
    {
        using var program = Process.Start(Bench($"http://127.0.0.1:{FreePort()}/mcp"))!;
        program.StandardInput.Close();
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
            Assert.Fail($"The program was still running after {Patience}.");
        }

        var written = $"{await output}{await errors}";
        Assert.Multiple(() =>
        {
            Assert.That(program.ExitCode, Is.Not.Zero, written);
            Assert.That(written, Does.Contain(nameof(ToolsetException)));
            Assert.That(written, Does.Contain("The server eye hasn't answered since this host started"));
        });
    }

    /// <summary>
    /// The program started from its own folder with this address for the Eye, outside Development so it reads nobody's
    /// secrets, and with none of the settings this machine may hold for a real run.
    /// </summary>
    private ProcessStartInfo Bench(string eyeAddress)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardError = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            WorkingDirectory = BenchProgram.Folder
        };
        start.ArgumentList.Add(BenchProgram.Assembly);

        var inherited = start.Environment.Keys
            .Where(key => SettingPrefixes.Any(prefix => key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        foreach (var key in inherited)
            start.Environment.Remove(key);

        start.Environment["DOTNET_ENVIRONMENT"] = "Production";
        start.Environment["Agent__LogDirectory"] = _logs;
        // The exchange rates' address is the closed one too, so the program asks nothing of the network.
        start.Environment["Agent__RatesUrl"] = eyeAddress;
        start.Environment["Llm__Profiles__anthropic__ApiKey"] = "no-real-key";
        start.Environment["McpServers__Servers__eye__Address"] = eyeAddress;
        return start;
    }

    /// <summary>A port on this machine that nothing listens on: one the system handed out and got back.</summary>
    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
