using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Opening;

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

    /// <summary>What the chat writes each time it waits for a question.</summary>
    private const string Prompt = "You: ";

    /// <summary>What the chat writes just before it asks the model.</summary>
    private const string ModelsTurn = "Assistant: ";

    /// <summary>What a person types to start the pretend Eye.</summary>
    private const string StartThePretendEye =
        "dotnet run --project src/Nagwag.Devices.Service -- --Device:Area=front-yard";

    /// <summary>What a person types to reach the Eye on the bench.</summary>
    private const string OpenTheTunnel =
        "ssh -N -o ExitOnForwardFailure=yes -L 127.0.0.1:5100:127.0.0.1:5100 nagwag-eye@nagwag-eye.local";

    /// <summary>What a person types to accept the tools' words.</summary>
    private const string AcceptTheTools = "dotnet user-secrets set \"McpServers:Servers:eye:Hash\" \"<the hash>\"";

    /// <summary>The settings a machine may hold for a real run, by how their variables start.</summary>
    private static readonly string[] SettingPrefixes = ["Agent__", "Llm__", "McpServers__", "Pictures__"];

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
            Assert.That(written, Does.Contain("cd src/Nagwag.Bench.Cli"));
            Assert.That(written, Does.Not.Contain("ApiKey"));
            Assert.That(written, Does.Not.Contain("Anthropic key"));
        });
    }

    /// <summary>
    /// A question typed without quotes comes in as words, so the program says how to type it before it looks for
    /// anything, rather than ask the first word alone.
    /// </summary>
    [Test]
    public async Task WithAQuestionThatIsntQuoted_TheProgram_ShowsTheQuotes()
    {
        var start = Bench();
        foreach (var word in new[] { "pan", "to", "20" })
            start.ArgumentList.Add(word);

        var written = await RunToItsStopAsync(start);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("Put your whole question inside quotes."));
            Assert.That(written, Does.Contain("dotnet run -- \"Do you notice anything?\""));
            Assert.That(written, Does.Not.Contain("Anthropic key"), "the stop speaks alone");
        });
    }

    /// <summary>
    /// With settings that name no Eye the program says which toolset is missing, in one whole sentence.
    /// </summary>
    [Test]
    public async Task WithNoEyeInTheSettings_TheProgram_SaysItMissesTheEye()
    {
        var settings = JsonNode.Parse(await File.ReadAllTextAsync(BenchProgram.PathOf("appsettings.json")))!.AsObject();
        settings.Remove("McpServers");
        // A folder beside the logs' one: the framework refuses logs inside the folder a program runs in.
        var folder = Directory.CreateDirectory(Path.Combine(_folder, "no-eye")).FullName;
        await File.WriteAllTextAsync(Path.Combine(folder, "appsettings.json"), settings.ToJsonString());
        var start = Bench();
        start.WorkingDirectory = folder;
        start.Environment[KeyVariable] = StandInKey;
        start.Environment.Remove(EyeAddressVariable);

        var written = await RunToItsStopAsync(start);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Match(@"Unknown toolset\(s\): eye\. Valid names: [a-z, -]+\.\r?\n"));
            Assert.That(written, Does.Contain(StartThePretendEye));
            Assert.That(written, Does.Not.Contain("Don't count its answers"), "no Eye was asked");
        });
    }

    /// <summary>
    /// With the choice of a model left blank the program says that, and never asks for a key: no setting would hold it.
    /// </summary>
    [Test]
    public async Task WithNoModelChosen_TheProgram_NamesTheSettingThatChoosesOne()
    {
        var start = Bench();
        start.Environment["Llm__Profile"] = " ";

        var written = await RunToItsStopAsync(start);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("No model is chosen: the setting Llm:Profile is blank."));
            Assert.That(written, Does.Not.Contain("Anthropic key"), "the stop speaks alone");
        });
    }

    /// <summary>With no key the program names the setting, before it looks for an Eye.</summary>
    [Test]
    public async Task WithNoKey_TheProgram_NamesTheSetting()
    {
        var written = await RunToItsStopAsync(Bench());

        Assert.Multiple(() =>
        {
            // The command asks for the key itself, so it never shows on the screen.
            Assert.That(written, Does.Contain(
                $"dotnet user-secrets set \"{KeySetting}\" (Read-Host \"Paste your key\" -MaskInput)"));
            Assert.That(written, Does.Contain("PowerShell 7.1 or newer"));
            Assert.That(written, Does.Not.Contain("The server eye"));
        });
    }

    /// <summary>
    /// A photo an earlier chat left behind is cleaned up at every start, even one that stops for a missing key. One
    /// that another chat still holds open stays.
    /// </summary>
    [Test]
    public async Task WithNoKey_TheProgram_StillClearsThePhotosLeftBehind()
    {
        const string left = "photo-20261223T201500Z-0123456789abcdef.jpg";
        const string held = "photo-20261223T201500Z-00000000000000aa.jpg";
        var photos = Directory.CreateDirectory(Path.Combine(_folder, "data", "Nagwag", "bench-photos")).FullName;
        await File.WriteAllTextAsync(Path.Combine(photos, left), "left behind");
        await File.WriteAllTextAsync(Path.Combine(photos, held), "still looked at");

        string written;
        await using (new FileStream(Path.Combine(photos, held), FileMode.Open, FileAccess.Read, FileShare.Read))
            written = await RunToItsStopAsync(Bench());

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain($"dotnet user-secrets set \"{KeySetting}\""));
            Assert.That(Directory.GetFiles(photos).Select(Path.GetFileName), Is.EqualTo(new[] { held }));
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
            Assert.That(written, Does.Not.Contain("Don't count its answers"), "the stop speaks alone");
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

        // The input is closed, so the program asks once, hears nothing and ends well.
        var written = await RunToItsEndAsync(await BenchWithTheEyeAcceptedAsync(), exitCode: 0);

        const string parts =
            "camera_module, head_position, radar, heat_sensor, thermal_sensor, infrared_lights, speaker, board_link";
        var beforeItAsks = written.Split(Prompt)[0].TrimEnd();
        Assert.That(beforeItAsks, Does.EndWith(
            $"Pretend on this Eye: {parts}. An order to one of those does nothing real. The Eye is in watching."));
    }

    /// <summary>
    /// With the setting on that lets a picture go to Claude, the program says so before it asks for a question. With a
    /// word in it that it can't read, it starts as usual and says nothing of it, since it is off then.
    /// </summary>
    [TestCase("true", true)]
    [TestCase("treu", false)]
    public async Task ThatAPictureMayGoToClaude_IsSaid_BeforeItAsks(string held, bool said)
    {
        await using var eye = await PretendEye.StartAsync();
        var start = await BenchWithTheEyeAcceptedAsync();
        start.Environment["Pictures__GoToClaude"] = held;

        var written = await RunToItsEndAsync(start, exitCode: 0);

        const string line =
            "Pictures:GoToClaude is on: when you ask what the camera sees, one new picture goes to Claude.";
        Assert.That(written.Split(Prompt)[0].Contains(line), Is.EqualTo(said), written);
    }

    /// <summary>
    /// The chat opens under the name people know it by, with what it is for, what it runs on, and how the Eye's camera
    /// is. The ordinary lines of the log stay off the screen and in the run's file.
    /// </summary>
    [Test]
    public async Task TheChat_OpensUnderItsName_WithTheCamerasRow_AndNoOrdinaryLogLine()
    {
        await using var eye = await PretendEye.StartAsync();

        var written = await RunToItsEndAsync(await BenchWithTheEyeAcceptedAsync(), exitCode: 0);

        var log = await File.ReadAllTextAsync(
            Directory.GetFiles(Path.Combine(_folder, "logs"), "*.log", SearchOption.AllDirectories).Single());
        Assert.Multiple(() =>
        {
            Assert.That(written, Does.StartWith("=== louis-agent Eye ==="), log);
            Assert.That(written, Does.Contain("A security camera you can talk to. Still being built."));
            Assert.That(written, Does.Contain("Runs on louis-agent 0.5.1"));
            Assert.That(written, Does.Match(@"  Camera   ok   pretend\r?\n"));
            Assert.That(log, Does.Contain("[INFO]"));
            Assert.That(written, Does.Not.Contain("[INFO]"));
        });
    }

    /// <summary>
    /// The Eye goes while the program waits for a line, and another takes its port. What is typed then goes to nobody,
    /// the model included: the program says that the Eye changed, and ends. A command lists no tools of the old Eye.
    /// </summary>
    [TestCase("pan to 20")]
    [TestCase("/tools")]
    public async Task WhenAnotherEyeTookItsPlace_TheProgram_Ends_BeforeAnyModelIsAsked(string typed)
    {
        const string nonePretend =
            """
            {"state":"watching","readiness":"ready","parts":[],"heldWork":null,"monitoring":[],"pretendParts":[],
            "picturesInWatching":"off","lastWaking":null}
            """;
        await using var eye = await PretendEye.StartAsync();
        await using var another = new AnsweringEye(nonePretend, port: 5100);

        var written = await RunToItsEndAsync(await BenchWithTheEyeAcceptedAsync(), exitCode: 1, async typing =>
        {
            await eye.DisposeAsync();
            await another.StartAsync();
            await typing.WriteLineAsync(typed);
        });

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("This chat is over: the Eye no longer answers as it did"));
            Assert.That(written, Does.Contain("What you just typed was not run."));
            Assert.That(written, Does.Not.Contain(ModelsTurn));
            Assert.That(written, Does.Not.Contain("before it runs:"));
        });
    }

    /// <summary>
    /// Typed where the program asks for a question, the word that means yes for the whole chat goes to no model, and
    /// the program says that it has no such yes and asks again.
    /// </summary>
    [Test]
    public async Task AYesForTheChat_IsRefusedByTheRealProgram()
    {
        await using var eye = await PretendEye.StartAsync();

        var written = await RunToItsEndAsync(await BenchWithTheEyeAcceptedAsync(), exitCode: 0,
            typing => typing.WriteLineAsync("a"));

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("so there is no yes for the whole chat."));
            Assert.That(written.Split(Prompt), Has.Length.EqualTo(3), "it asks twice");
            Assert.That(written, Does.Not.Contain(ModelsTurn));
        });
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
    /// gives back all it wrote. Its input closes once it asked for a question and this was done, or at once with
    /// nothing to do.
    /// </summary>
    private static async Task<string> RunToItsEndAsync(ProcessStartInfo start, int exitCode,
        Func<TextWriter, Task>? onceItAsks = null)
    {
        using var program = Process.Start(start)!;
        var errors = program.StandardError.ReadToEndAsync();
        var output = "";

        using var patience = new CancellationTokenSource(Patience);
        try
        {
            if (onceItAsks is not null)
            {
                output = await ReadToThePromptAsync(program.StandardOutput, patience.Token);
                await onceItAsks(program.StandardInput);
            }

            program.StandardInput.Close();
            output += await program.StandardOutput.ReadToEndAsync(patience.Token);
            await program.WaitForExitAsync(patience.Token);
        }
        catch (OperationCanceledException)
        {
            Assert.Fail($"The program was still running after {Patience}.");
        }
        finally
        {
            if (!program.HasExited)
                program.Kill(entireProcessTree: true);
        }

        var written = $"{output}{await errors}";
        Assert.Multiple(() =>
        {
            Assert.That(program.ExitCode, Is.EqualTo(exitCode), written);
            Assert.That(written, Does.Not.Contain("Unhandled exception"));
            Assert.That(written, Does.Not.Contain("   at "));
        });
        return written;
    }

    /// <summary>All the program wrote up to where it waits for a question, or all of it when it never asks.</summary>
    private static async Task<string> ReadToThePromptAsync(TextReader output, CancellationToken cancellationToken)
    {
        var read = new StringBuilder();
        var next = new char[1];
        while (!read.ToString().EndsWith(Prompt, StringComparison.Ordinal) &&
               await output.ReadAsync(next, cancellationToken) > 0)
            read.Append(next);
        return read.ToString();
    }

    /// <summary>
    /// The program as a person starts it once they accepted the tools of the Eye that runs now, at the address the
    /// program is committed with.
    /// </summary>
    private async Task<ProcessStartInfo> BenchWithTheEyeAcceptedAsync()
    {
        var settings = new ConfigurationBuilder().AddJsonFile(BenchProgram.PathOf("appsettings.json")).Build();
        var tools = settings.GetSection("McpServers:Servers:eye:Tools").Get<List<string>>()!;
        var start = Bench();
        start.Environment[KeyVariable] = StandInKey;
        start.Environment[HashVariable] = await PretendEye.HashOfAsync(BenchComposition.EyeAddress(settings)!, tools);
        start.Environment.Remove(EyeAddressVariable);
        return start;
    }

    /// <summary>
    /// The program started from its own folder with nothing at the Eye's address, nothing at the model's and no key,
    /// outside Development so it reads nobody's secrets, away from the person's own photos, and with none of the
    /// settings this machine may hold for a real run.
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
        // The photos go to the test's own folder too, never to the person's.
        start.Environment["LOCALAPPDATA"] = Path.Combine(_folder, "data");
        start.Environment["Agent__LogDirectory"] = Path.Combine(_folder, "logs");
        // The exchange rates' address and the model's are the closed one too, so the program asks nothing of the
        // network, not even when a line gets through that shouldn't.
        start.Environment["Agent__RatesUrl"] = nowhere;
        start.Environment["Llm__Profiles__anthropic__Endpoint"] = nowhere;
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
