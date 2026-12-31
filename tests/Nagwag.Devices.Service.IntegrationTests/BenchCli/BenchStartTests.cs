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

    /// <summary>Where a person reads how to start the pretend Eye.</summary>
    private const string StartThePretendEye =
        "For trying without one, the chat's page says how to start the pretend Eye.";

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
            Assert.That(written, Does.Contain("There is no key for the model claude-haiku-5-5"));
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
            Assert.That(written, Does.Not.Contain("There is no key"), "the stop speaks alone");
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
            Assert.That(written, Does.Not.Contain("There is no key"), "the stop speaks alone");
        });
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
        var theirs = Path.Combine(_chat.Folder, "data", "louis-agent Eye", "bench-photos");
        var photos = Directory.CreateDirectory(theirs).FullName;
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
    /// With nothing at the Eye's address and its input from elsewhere, the program doesn't wait: it says so in one
    /// sentence, and the kind of failure and the way to reach an Eye go to the log. A program that didn't ask for the
    /// Eye's tools by name would open a chat without them instead, and end well once its input closed.
    /// </summary>
    [Test]
    public async Task WithNoEyeToReach_TheProgram_SaysItIsNotOn_AndLogsTheRest()
    {
        var start = _chat.Prepare();
        start.Environment[KeyVariable] = StandInKey;

        var written = await RunToItsStopAsync(start);

        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain("Your Eye isn't on. Switch it on and start me again."));
            Assert.That(written, Does.Not.Contain("Exception").And.Not.Contain("ssh -N"));
            Assert.That(written, Does.Not.Contain("Don't count its answers"), "the stop speaks alone");
            Assert.That(written, Does.Not.Contain(StandInKey));
            Assert.That(_chat.ReadLog(), Does.Contain("(HttpRequestException)").And.Contain(OpenTheTunnel)
                .And.Contain("docs/guides/ask-the-eye-from-a-terminal.md"));
        });
    }

    /// <summary>
    /// Any other failure, here a workspace that holds the logs, which the framework refuses, is said in one sentence
    /// with where the log is, and the log gets all of it.
    /// </summary>
    [Test]
    public async Task AFailureNobodyElseCatches_IsSaidInOneSentence_AndLoggedWhole()
    {
        var start = _chat.Prepare();
        start.Environment[KeyVariable] = StandInKey;
        start.Environment["Agent__WorkspaceRoot"] = _chat.Folder;
        // No address, so no Eye is asked and the start goes on to making the agent.
        start.Environment[EyeAddressVariable] = "no-address";

        var written = await RunToItsStopAsync(start);

        var logs = Path.Combine(_chat.Folder, "logs");
        Assert.Multiple(() =>
        {
            Assert.That(written, Does.Contain(
                $"Something went wrong, and I had to stop. What happened is in the log, in {logs}."));
            Assert.That(written, Does.Not.Contain("Exception"));
            Assert.That(_chat.ReadLog(), Does.Contain("Exception").And.Contain("   at "));
        });
    }

    /// <summary>
    /// With an Eye it may order, the program says which Eye that is before it asks for a question.
    /// </summary>
    [Test]
    public async Task WithAnEyeItMayOrder_TheProgram_SaysWhichEyeItIs_BeforeItAsks()
    {
        await using var eye = await PretendEye.StartAsync();

        // The input is closed, so the program asks once, hears nothing and ends well.
        var written = await RunToItsEndAsync(await BenchWithTheEyeAcceptedAsync(), exitCode: 0);

        // Each system's console ends a line its own way.
        var beforeItAsks = written.Split(Prompt)[0].TrimEnd().ReplaceLineEndings("\n");
        // The test's program has no console, so its screen has no colour. Where asked photos stay is said last.
        var events = Path.Combine(_chat.Folder, "events");
        Assert.That(beforeItAsks, Does.EndWith($"""
            I'm not watching by myself. Your Eye is on.
            This is a pretend Eye.
            This screen has no colour, so what I notice by myself shows only once you press Enter.
            Photos I look at while I watch, and photos you ask for, are kept in {events}, for 7 days and up to 20 GB.
            """.ReplaceLineEndings("\n")));

        // What the screen says in short stands whole in the chat's log.
        var logs = Directory.EnumerateFiles(Path.Combine(_chat.Folder, "logs"), "*", SearchOption.AllDirectories);
        Assert.That(string.Concat(logs.Select(File.ReadAllText)),
            Does.Contain("The Eye at the chat's start is in watching. Not ok: "));
    }

    /// <summary>
    /// Where photos go is said before it asks for a question, with nothing set at all too: then it watches, and photos
    /// go to the model of the settings, here at a closed address on this computer.
    /// </summary>
    [TestCase(null, true)]
    [TestCase("true", true)]
    [TestCase("false", false)]
    public async Task WherePhotosGo_IsSaid_BeforeItAsks(string? held, bool said)
    {
        await using var eye = await PretendEye.StartAsync();
        var start = await BenchWithTheEyeAcceptedAsync();
        start.Environment.Remove("Pictures__GoToTheAi");
        start.Environment.Remove("Pictures__LookByThemselves");
        if (held is not null) start.Environment["Pictures__GoToTheAi"] = held;

        var before = (await RunToItsEndAsync(start, exitCode: 0)).Split(Prompt)[0];

        Assert.Multiple(() =>
        {
            Assert.That(before.Contains("Photos go to claude-haiku-5-5 on this computer."), Is.EqualTo(said), before);
            Assert.That(before.Contains("I'm watching. Your Eye is on."), Is.EqualTo(said), before);
        });
    }

    /// <summary>
    /// The setting's old name at true is one line of the log and stops nothing. At false it stops the start, so whoever
    /// once said no is never overruled, and so does a word nobody can read under the new name.
    /// </summary>
    [TestCase("Pictures__GoToClaude", "true", 0, "Pictures:GoToClaude has a new name: Pictures:GoToTheAi.")]
    [TestCase("Pictures__GoToClaude", "false", 1, "dotnet user-secrets set \"Pictures:GoToTheAi\" false")]
    [TestCase("Pictures__GoToTheAi", "treu", 1, "Pictures:GoToTheAi can't be read. It is true or false.")]
    public async Task TheOldName_AndAWordNobodyCanRead_AreTold(string name, string held, int exitCode, string said)
    {
        await using var eye = await PretendEye.StartAsync();
        var start = await BenchWithTheEyeAcceptedAsync();
        start.Environment.Remove("Pictures__GoToTheAi");
        start.Environment[name] = held;

        var written = await RunToItsEndAsync(start, exitCode);

        // A start that goes on keeps the line off the screen.
        if (exitCode != 0)
        {
            Assert.That(written, Does.Contain(said));
            return;
        }

        Assert.That(written, Does.Not.Contain(said));
        Assert.That(_chat.ReadLog(), Does.Contain(said));
    }

    /// <summary>An old limit on money stops nothing, and the screen says that it is no longer a limit.</summary>
    [Test]
    public async Task AnOldLimitOnMoney_IsSaidOnTheScreen()
    {
        await using var eye = await PretendEye.StartAsync();
        var start = await BenchWithTheEyeAcceptedAsync();
        start.Environment["Awake__DayDollars"] = "2";

        var written = await RunToItsEndAsync(start, exitCode: 0);

        Assert.That(written, Does.Contain(
            "No longer a limit: Awake:DayDollars. What the AI may cost is limited on your API account."));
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
            Assert.That(written, Does.Match(@"\A=== louis-agent Eye Version .+ ===\r?\n"), log);
            Assert.That(written, Does.Contain("A security camera you can talk to. Still being built."));
            Assert.That(written, Does.Contain("Runs on louis-agent 0.6.1"));
            Assert.That(written, Does.Match(@"  Camera +ok +pretend\r?\n"));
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

        var written = await RunToItsStopAsync(_chat.FromACopyWithNoList(start));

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
