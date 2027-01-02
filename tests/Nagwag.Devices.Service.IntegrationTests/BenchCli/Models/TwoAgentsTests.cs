using System.Diagnostics;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Awake;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;

/// <summary>
/// The Looking agent and the Manager agent on a model each: every photo goes to the first alone, and each is asked with
/// its own key and effort. No model is a real one, and no key is anybody's.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class TwoAgentsTests
{
    /// <summary>The model of the profile the Looking agent has here.</summary>
    private const string Sonnet = "claude-sonnet-5-6";

    private const string LookingsKey = "marker-looking-key";
    private const string Said = "Man 1 sits at the desk.";

    /// <summary>The same as the person reads it: by what he wears, with no number.</summary>
    private const string SaidToThem = "The man in the black coat sits at the desk.";

    /// <summary>What the reader answers when the person asks what the camera sees.</summary>
    private const string View =
        """
        {"seen":[{"what":"A person stands by a gate.","pictures":[1]}],"cannot_tell":[],"people":"one",
        "writing_to_you":false}
        """;

    /// <summary>The photo as a request holds it.</summary>
    private static string Photo => Convert.ToBase64String(Picture);

    /// <summary>
    /// A movement and then a question: each photo is read by the Looking agent's model, at its effort, and the
    /// Manager's gets the words alone.
    /// </summary>
    [Test]
    public async Task EveryPhoto_GoesToTheLookingAgentAlone()
    {
        await using var eye = await StartInAnAlertAsync();
        using var photos = new PretendPhotos();
        var looking = Looking();
        looking.AddWords(OneMan());
        looking.AddWords(View);
        var manager = new ScriptedModel
        {
            Usage = Small,
            Looking = looking
        };
        manager.AddReply(End("SomethingNew", Said));

        await BenchChat.RunAsync(manager, OnTwoModels(goToTheAi: true), photos, async chat =>
        {
            await using (var woken = await WokenChat.StartAsync(chat, eye))
            {
                await MoveAsync(eye);
                await UntilLinesAsync(woken, 1, "What it says");
                Assert.That(woken.Lines[0], Does.Contain(SaidToThem));
            }

            var told = await chat.DescribeViewAsync(View);
            Assert.That(told.Read, Does.Contain("A person stands by a gate."));
        });

        var read = looking.Requests.All;
        Assert.Multiple(() =>
        {
            Assert.That(read, Has.Count.EqualTo(2));
            Assert.That(read.Select(Written), Has.All.Contains(Photo));
            Assert.That(read.Select(request => request.Parts["settings"].ToLowerInvariant()),
                Has.All.Contains("\"effort\":\"low\""));
            Assert.That(manager.Requests.All, Is.Not.Empty);
            Assert.That(manager.Requests.All.Concat(manager.FirstSightRequests.All).Select(Written),
                Has.None.Contains(Photo));
        });
    }

    /// <summary>With the person's switch off neither gets a photo, and the Looking agent's is asked nothing.</summary>
    [Test]
    public async Task WithTheSwitchOff_NeitherGetsAPhoto()
    {
        await using var eye = await StartInAnAlertAsync();
        using var photos = new PretendPhotos();
        var looking = Looking();
        var manager = new ScriptedModel { Looking = looking };

        await BenchChat.RunAsync(manager, OnTwoModels(goToTheAi: false), photos, async chat =>
        {
            var told = await chat.DescribeViewAsync(View);
            Assert.That(told.Read, Does.Contain("switched off"));
        });

        Assert.Multiple(() =>
        {
            Assert.That(looking.Requests.All.Concat(looking.FirstSightRequests.All), Is.Empty);
            Assert.That(manager.Requests.All.Select(Written), Is.Not.Empty.And.None.Contains(Photo));
            Assert.That(eye.Camera.PicturesAsked, Is.Zero);
        });
    }

    /// <summary>
    /// The program itself, each model at a server of its own: after a movement the Looking agent's is asked under its
    /// key and gets the photo, the Manager's never does, and the start names both and where photos go.
    /// </summary>
    [Test]
    public async Task TheProgram_AsksEachModelUnderItsOwnKey()
    {
        await using var eye = await StartInAnAlertAsync();
        using var looks = new ModelStandIn();
        using var manages = new ModelStandIn();
        using var program = new ChatProgram();
        var start = await OnBothAsync(program, looks.Address, manages.Address);

        var written = await RunToItsEndAsync(start, exitCode: 0, async typing =>
        {
            await Task.Delay(TimeSpan.FromSeconds(2));
            eye.Presence.Sense(Reading(someone: true));
            await UntilAsync(() => looks.Bodies.Count > 0, "A look");
            await typing.WriteLineAsync("Say hello.");
            await UntilAsync(() => manages.Bodies.Count > 0, "An answer");
        });

        Assert.Multiple(() =>
        {
            Assert.That(looks.Bodies, Has.Some.Contains(Photo));
            Assert.That(looks.Keys, Is.All.EqualTo(LookingsKey));
            Assert.That(manages.Bodies, Has.None.Contains(Photo));
            Assert.That(manages.Keys, Is.All.EqualTo(StandInKey));
            Assert.That(written, Does.Match("Looking agent.*claude-sonnet-5-6.*effort low"));
            Assert.That(written, Does.Match("Manager agent.*claude-haiku-5-5.*effort off"));
            Assert.That(written, Does.Contain($"Photos go to {Sonnet} on this computer."));
            Assert.That($"{written}{program.ReadLog()}", Does.Not.Contain(LookingsKey));

            // What it looked at is on this computer as it was taken, and the start said where.
            var events = Path.Combine(program.Folder, "events");
            Assert.That(written, Does.Contain(
                $"Photos I look at while I watch, and photos you ask for, are kept in {events}, for 7 days"));
            var kept = Directory.GetFiles(events, "photo-1.jpg", SearchOption.AllDirectories);
            Assert.That(kept.Select(File.ReadAllBytes), Is.Not.Empty.And.All.EqualTo(Picture));
        });
    }

    /// <summary>The effort written for the Manager agent is what its model is told, over its profile's.</summary>
    [Test]
    public async Task TheManagersEffort_ReachesItsModel()
    {
        await using var eye = await PretendEye.StartAsync();
        using var model = new ModelStandIn();
        using var program = new ChatProgram();
        var start = await PrepareAsync(program);
        start.Environment["Llm__Profile"] = "ollama";
        start.Environment["Llm__Profiles__ollama__Endpoint"] = model.Address;
        start.Environment["Llm__Profiles__ollama__Thinking"] = "";
        start.Environment["Agents__ManagerAgent__Effort"] = "medium";
        start.ArgumentList.Add("Say hello.");

        await RunToItsEndAsync(start, exitCode: 0);

        Assert.That(model.Bodies, Is.Not.Empty.And.All.Contains("\"think\":\"medium\""));
    }

    /// <summary>A Looking agent's model that lacks its key stops the start, which names the setting.</summary>
    [Test]
    public async Task WithoutTheLookingAgentsKey_TheStartNamesIt()
    {
        using var program = new ChatProgram();
        var start = program.Prepare();
        start.Environment[KeyVariable] = StandInKey;
        start.Environment["Agents__LookingAgent__Profile"] = "sonnet";
        start.Environment["Pictures__GoToTheAi"] = "true";
        // A model elsewhere would stop the start for the photos, before its key is looked for.
        start.Environment["Pictures__StayHere"] = "false";

        Assert.That(await RunToItsStopAsync(start), Does.Contain("Llm:Profiles:sonnet:ApiKey"));
    }

    /// <summary>The Looking agent's model, before anything is asked of it.</summary>
    private static ScriptedModel Looking() => new()
    {
        Name = Sonnet,
        Usage = Small
    };

    /// <summary>The settings of a chat whose Looking agent has a model of its own, told to think a little.</summary>
    private static Dictionary<string, string?> OnTwoModels(bool goToTheAi)
    {
        var settings = Switches(goToTheAi);
        settings["Llm:Profiles:sonnet:Provider"] = ScriptedProvider.ProviderName;
        settings["Agents:LookingAgent:Profile"] = "sonnet";
        settings["Agents:LookingAgent:Effort"] = "low";
        return settings;
    }

    /// <summary>All of a request, as its model got it.</summary>
    private static string Written(KeptRequest request) => string.Join('\n', request.Parts.Values);

    /// <summary>The program with its two agents at these addresses, which looks by itself.</summary>
    private static async Task<ProcessStartInfo> OnBothAsync(ChatProgram program, string looks, string manages)
    {
        var start = await PrepareAsync(program);
        start.Environment[KeyVariable] = StandInKey;
        start.Environment["Llm__Profiles__anthropic__Endpoint"] = manages;
        start.Environment["Llm__Profiles__sonnet__Endpoint"] = looks;
        start.Environment["Llm__Profiles__sonnet__ApiKey"] = LookingsKey;
        start.Environment["Agents__LookingAgent__Profile"] = "sonnet";
        start.Environment["Agents__LookingAgent__Effort"] = "low";
        start.Environment["Agents__ManagerAgent__Effort"] = "off";
        start.Environment["Pictures__GoToTheAi"] = "true";
        // The start says where photos go only while they may leave.
        start.Environment["Pictures__StayHere"] = "false";
        start.Environment["Pictures__LookByThemselves"] = "true";
        return start;
    }

    /// <summary>The program with the pretend Eye's tools accepted.</summary>
    private static async Task<ProcessStartInfo> PrepareAsync(ChatProgram program)
    {
        var start = program.Prepare();
        start.Environment.Remove(EyeAddressVariable);
        start.Environment[EyeTools.MovingHashSetting.Replace(":", "__")] = await HashOfAsync(hasNoMotors: false);
        return start;
    }
}
