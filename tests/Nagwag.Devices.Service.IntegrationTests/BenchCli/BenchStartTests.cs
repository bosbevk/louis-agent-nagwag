using System.Diagnostics;
using System.Text.Json.Nodes;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Opening;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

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
    /// <summary>The setting a person keeps their key in.</summary>
    private const string KeySetting = "Llm:Profiles:anthropic:ApiKey";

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

    private ChatProgram _chat = null!;

    /// <summary>The program, in an empty folder of the test's own.</summary>
    [SetUp]
    public void MakeTheProgramReady() => _chat = new ChatProgram();

    /// <summary>The folder goes once the test is done, with any logs in it.</summary>
    [TearDown]
    public void RemoveItsFolder() => _chat.Dispose();

    /// <summary>
    /// Double-clicked or started from anywhere, the program reads the settings that are its own, so it gets as far as
    /// looking for the key.
    /// </summary>
    [Test]
    public async Task FromAnotherFolder_TheProgram_FindsItsOwnSettings()
    {
        var start = _chat.Prepare();
        start.WorkingDirectory = _chat.Folder;

        var written = await RunToItsStopAsync(start);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Not.Contain("There is no appsettings.json"));
            Assert.That(written, Does.Contain("There is no Anthropic key"));
        });
    }

    /// <summary>
    /// A question typed without quotes comes in as words, so the program says how to type it before it looks for
    /// anything, rather than ask the first word alone.
    /// </summary>
    [Test]
    public async Task WithAQuestionThatIsntQuoted_TheProgram_ShowsTheQuotes()
    {
        var start = _chat.Prepare();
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
        // A copy of the program with these beside it, as a published one has its own. It stands beside the logs'
        // folder, since the framework refuses logs inside the folder a program's files are in.
        var copy = CopyTheProgram(Path.Combine(_chat.Folder, "no-eye"));
        await File.WriteAllTextAsync(Path.Combine(copy, "appsettings.json"), settings.ToJsonString());
        var start = _chat.Prepare();
        start.ArgumentList[0] = Path.Combine(copy, Path.GetFileName(BenchProgram.Assembly));
        start.WorkingDirectory = copy;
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
        var start = _chat.Prepare();
        start.Environment["Llm__Profile"] = " ";

        var written = await RunToItsStopAsync(start);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("No model is chosen: the setting Llm:Profile is blank."));
            Assert.That(written, Does.Not.Contain("Anthropic key"), "the stop speaks alone");
        });
    }

    /// <summary>The built program and its prices, copied to this folder.</summary>
    private static string CopyTheProgram(string folder)
    {
        var built = Path.GetDirectoryName(BenchProgram.Assembly)!;
        foreach (var file in Directory.GetFiles(built, "*", SearchOption.AllDirectories))
        {
            var copied = Path.Combine(folder, Path.GetRelativePath(built, file));
            Directory.CreateDirectory(Path.GetDirectoryName(copied)!);
            File.Copy(file, copied);
        }

        File.Copy(BenchProgram.PathOf("prices.json"), Path.Combine(folder, "prices.json"));
        return folder;
    }

    /// <summary>With no key the program names the setting, before it looks for an Eye.</summary>
    [Test]
    public async Task WithNoKey_TheProgram_NamesTheSetting()
    {
        var written = await RunToItsStopAsync(_chat.Prepare());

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
        var photos = Directory.CreateDirectory(Path.Combine(_chat.Folder, "data", "Nagwag", "bench-photos")).FullName;
        await File.WriteAllTextAsync(Path.Combine(photos, left), "left behind");
        await File.WriteAllTextAsync(Path.Combine(photos, held), "still looked at");

        string written;
        await using (new FileStream(Path.Combine(photos, held), FileMode.Open, FileAccess.Read, FileShare.Read))
            written = await RunToItsStopAsync(_chat.Prepare());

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
        var start = _chat.Prepare();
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
            "camera, head, radar, motion sensor, heat camera, infrared lights, speaker, link to the siren's board";
        // Each system's console ends a line its own way.
        var beforeItAsks = written.Split(Prompt)[0].TrimEnd().ReplaceLineEndings("\n");
        Assert.That(beforeItAsks, Does.EndWith(
            $"Pretend, so nothing real happens there: {parts}.\nThe Eye is in watching.\n" +
            "Photos don't open by themselves here: that switch is off."));

        // What the screen says in short stands whole in the chat's log.
        var logs = Directory.EnumerateFiles(Path.Combine(_chat.Folder, "logs"), "*", SearchOption.AllDirectories);
        Assert.That(string.Concat(logs.Select(File.ReadAllText)),
            Does.Contain("The Eye at the chat's start is in watching. Not ok: "));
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
            Directory.GetFiles(Path.Combine(_chat.Folder, "logs"), "*.log", SearchOption.AllDirectories).Single());
        Assert.Multiple(() =>
        {
            Assert.That(written, Does.StartWith("=== louis-agent Eye ==="), log);
            Assert.That(written, Does.Contain("A security camera you can talk to. Still being built."));
            Assert.That(written, Does.Contain("Runs on louis-agent 0.6.0"));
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
            $$"""
            {"state":"watching","readiness":"ready","parts":[],"heldWork":null,"monitoring":[],"pretendParts":[],
            "picturesInWatching":"off","newestEvent":null,{{AnsweringEye.UnreadWarmth}}}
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
            Assert.That(written, Does.Contain("Another Eye answers now, so I've stopped listening."));
            Assert.That(written, Does.Contain("This chat is over. What you just typed was not run."));
            Assert.That(written, Does.Not.Contain(ModelsTurn));
            Assert.That(written, Does.Not.Contain("before it runs:"));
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
        var start = _chat.Prepare();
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

    /// <summary>
    /// The program as a person starts it once they accepted the tools of the Eye that runs now, at the address the
    /// program is committed with.
    /// </summary>
    private async Task<ProcessStartInfo> BenchWithTheEyeAcceptedAsync() =>
        _chat.PrepareForTheEye((EyeTools.MovingHashSetting, await HashOfAsync(hasNoMotors: false)));
}
