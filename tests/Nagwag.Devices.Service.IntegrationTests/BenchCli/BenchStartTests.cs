using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli;

/// <summary>
/// The bench's command line as a real process, started the way a person starts it. With something missing it ends by
/// itself and says in plain words what to do, and with nothing missing it says which Eye it orders before it asks for
/// a question. No model is asked and no key of anyone's is used.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class BenchStartTests
{
    /// <summary>Stands in for a person's key where the program has to get past looking for one.</summary>
    private const string StandInKey = "no-real-key";

    /// <summary>The setting a person keeps their key in.</summary>
    private const string KeySetting = "Llm:Profiles:anthropic:ApiKey";

    /// <summary>The same setting as a variable of the process.</summary>
    private const string KeyVariable = "Llm__Profiles__anthropic__ApiKey";

    /// <summary>The Eye's address as a variable of the process.</summary>
    private const string EyeAddressVariable = "McpServers__Servers__eye__Address";

    /// <summary>The hash of the tools a person accepted, as a variable of the process.</summary>
    private const string HashVariable = "McpServers__Servers__eye__Hash";

    /// <summary>What a person types to start the pretend Eye.</summary>
    private const string StartThePretendEye =
        "dotnet run --project src/Nagwag.Devices.Service -- --Device:Area=front-yard";

    /// <summary>What a person types to reach the Eye on the bench.</summary>
    private const string OpenTheTunnel =
        "ssh -N -o ExitOnForwardFailure=yes -L 127.0.0.1:5100:127.0.0.1:5100 nagwag-eye@nagwag-eye.local";

    /// <summary>What a person types to accept the tools' words.</summary>
    private const string AcceptTheTools = "dotnet user-secrets set \"McpServers:Servers:eye:Hash\" \"<the hash>\"";

    /// <summary>The settings a machine may hold for a real run, by how their variables start.</summary>
    private static readonly string[] SettingPrefixes = ["Agent__", "Llm__", "McpServers__"];

    /// <summary>How long the program may take to start, find what is missing and end.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    private string _folder = string.Empty;

    /// <summary>An empty folder of the test's own.</summary>
    [SetUp]
    public void MakeTheFolder() => _folder = Directory.CreateTempSubdirectory("bench-start-").FullName;

    /// <summary>The folder goes once the test is done, with any logs in it.</summary>
    [TearDown]
    public void RemoveTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>
    /// Started from another folder the program has no settings at all, so that is what it says, and never that a key
    /// is missing too.
    /// </summary>
    [Test]
    public async Task FromAnotherFolder_TheProgram_NamesTheFileItMisses_AndWhereItLooked()
    {
        var start = Bench();
        start.WorkingDirectory = _folder;

        var written = await RunToItsStopAsync(start);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain($"There is no appsettings.json in {_folder},"));
            Assert.That(written, Does.Not.Contain("ApiKey"));
            Assert.That(written, Does.Not.Contain("Anthropic key"));
        });
    }

    /// <summary>With no key the program names the setting, before it looks for an Eye.</summary>
    [Test]
    public async Task WithNoKey_TheProgram_NamesTheSetting()
    {
        var written = await RunToItsStopAsync(Bench());

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain($"dotnet user-secrets set \"{KeySetting}\" \"<your key>\""));
            Assert.That(written, Does.Not.Contain("The server eye"));
        });
    }

    /// <summary>
    /// With nothing at the Eye's address the program says so, and how to start an Eye or reach one. A program that
    /// didn't ask for the Eye's tools by name would open a chat without them instead, and end well once its input
    /// closed.
    /// </summary>
    [Test]
    public async Task WithNoEyeToReach_TheProgram_SaysHowToReachOne()
    {
        var start = Bench();
        start.Environment[KeyVariable] = StandInKey;

        var written = await RunToItsStopAsync(start);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("The server eye hasn't answered since this host started"));
            Assert.That(written, Does.Contain(StartThePretendEye));
            Assert.That(written, Does.Contain(OpenTheTunnel));
            Assert.That(written, Does.Contain("How to do both is in docs/guides/ask-the-eye-from-a-terminal.md."));
            Assert.That(written, Does.Not.Contain("pretend. Don't count its answers"), "the stop speaks alone");
            Assert.That(written, Does.Not.Contain(StandInKey));
        });
    }

    /// <summary>
    /// With an Eye it may order, the last thing the program says before it asks for a question is which Eye that is.
    /// </summary>
    [Test]
    public async Task WithAnEyeItMayOrder_TheProgram_SaysWhichEyeItIs_BeforeItAsks()
    {
        await using var eye = await PretendEye.StartAsync();
        var settings = new ConfigurationBuilder().AddJsonFile(BenchProgram.PathOf("appsettings.json")).Build();
        var tools = settings.GetSection("McpServers:Servers:eye:Tools").Get<List<string>>()!;
        var start = Bench();
        start.Environment[KeyVariable] = StandInKey;
        start.Environment[HashVariable] = await PretendEye.HashOfAsync(BenchComposition.EyeAddress(settings), tools);
        start.Environment.Remove(EyeAddressVariable);

        // The input is closed, so the program asks once, hears nothing and ends well.
        var written = await RunToItsEndAsync(start, exitCode: 0);

        const string parts =
            "camera_module, head_position, radar, heat_sensor, thermal_sensor, infrared_lights, speaker, board_link";
        var beforeItAsks = written.Split("You: ")[0].TrimEnd();
        Assert.That(beforeItAsks, Does.EndWith(
            $"Pretend on this Eye: {parts}. An order to one of those does nothing real. The Eye is in watching."));
    }

    /// <summary>
    /// With tools nobody has accepted yet, a person still sees what the Eye says of them and the hash that accepts
    /// them, and now also what to type with it.
    /// </summary>
    [Test]
    public async Task WithToolsNobodyAccepted_TheProgram_ShowsTheirWords_TheHash_AndHowToAcceptThem()
    {
        await using var eye = await PretendEye.StartAsync();
        var start = Bench();
        start.Environment[KeyVariable] = StandInKey;
        // The address the program is committed with, where the pretend Eye now answers.
        start.Environment.Remove(EyeAddressVariable);

        var written = await RunToItsStopAsync(start);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("The server eye lists camera_set_pan, description, part 1 of 1: Turns"));
            Assert.That(written, Does.Match("unavailable: .*:Hash isn't set.* set the key to [0-9a-f]{64} "));
            Assert.That(written, Does.Contain(AcceptTheTools));
            Assert.That(written, Does.Not.Contain(StandInKey));
        });
    }

    /// <summary>Runs the program until it stops because something is missing, and gives back all it wrote.</summary>
    private static Task<string> RunToItsStopAsync(ProcessStartInfo start) => RunToItsEndAsync(start, exitCode: 1);

    /// <summary>
    /// Runs the program until it ends by itself, holds that it ended with this code and without a stack trace, and
    /// gives back all it wrote.
    /// </summary>
    private static async Task<string> RunToItsEndAsync(ProcessStartInfo start, int exitCode)
    {
        using var program = Process.Start(start)!;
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
            Assert.That(program.ExitCode, Is.EqualTo(exitCode), written);
            Assert.That(written, Does.Not.Contain("Unhandled exception"));
            Assert.That(written, Does.Not.Contain("   at "));
        });
        return written;
    }

    /// <summary>
    /// The program started from its own folder with nothing at the Eye's address and no key, outside Development so
    /// it reads nobody's secrets, and with none of the settings this machine may hold for a real run.
    /// </summary>
    private ProcessStartInfo Bench()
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

        var nowhere = $"http://127.0.0.1:{FreePort()}/mcp";
        start.Environment["DOTNET_ENVIRONMENT"] = "Production";
        start.Environment["Agent__LogDirectory"] = Path.Combine(_folder, "logs");
        // The exchange rates' address is the closed one too, so the program asks nothing of the network.
        start.Environment["Agent__RatesUrl"] = nowhere;
        start.Environment[EyeAddressVariable] = nowhere;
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
