using Nagwag.Bench.Testing.Awake;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Bench.Testing.Pictures.Leaks;
using Nagwag.Testing;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Privacy.PrivacyStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Privacy;

/// <summary>
/// Through every way to a photo the Manager agent gets words alone, in every part of every request, and a Looking
/// agent's model that fails sends no photo to anybody else.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
[Category("Integration")]
[NonParallelizable]
public class ManagerSeesNoPhotoTests
{
    /// <summary>The model of the profile the Looking agent has here.</summary>
    private const string Sonnet = "claude-sonnet-5-6";

    private const string Said = "Man 1 sits at the desk with a cup.";

    /// <summary>The same as the person reads it: by what he wears, with no number.</summary>
    private const string SaidToThem = "The man in the black coat sits at the desk with a cup.";
    private const string Answer = """{"answer":"A cup.","can_tell":true,"sure":"sure","people":"one"}""";

    /// <summary>What the reader answers when the person asks what the camera sees.</summary>
    private const string View =
        """
        {"seen":[{"what":"A person stands by a gate.","pictures":[1]}],"cannot_tell":[],"people":"one",
        "writing_to_you":false}
        """;

    /// <summary>A real picture, since only one of those has a small copy and a cut.</summary>
    private static byte[] Night { get; } =
        File.ReadAllBytes(RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));

    /// <summary>
    /// The first word, a look, a question about it, a closer look, and then in the chat the kept photo, a view, a
    /// photo to show and the Eye's own picture tool: each reaches its photo, and none hands it to the Manager agent.
    /// </summary>
    [Test]
    public async Task ThroughEveryWayToAPhoto_TheManagerGetsWordsAlone()
    {
        await using var eye = await StartInAnAlertAsync(picture: Night);
        using var photos = new PretendPhotos();
        var looking = new ScriptedModel
        {
            Name = Sonnet,
            Usage = Small,
            FirstSight = """{"count":1,"who":"man","where":"left","sure":true}"""
        };
        // The look, the question about it, the closer look, and the question about the kept photo.
        looking.AddWords(OneMan(box: "320,240,640,720"));
        for (var question = 0; question < 3; question++) looking.AddWords(Answer);
        looking.AddWords(View);
        looking.AddWords(OneMan());
        var manager = new ScriptedModel
        {
            Usage = Small,
            Looking = looking
        };
        manager.AddReply(Call("LookNow", ("question", "What does he hold?")));
        manager.AddReply(Call("LookCloser", ("place", "P1"), ("question", "What is in his hand?")));
        manager.AddReply(End("SomethingNew", Said));
        List<string> read = [];

        await BenchChat.RunAsync(manager, OnTwoModels(), photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            await MoveAsync(eye);
            await UntilAsync(() => woken.Lines.Any(line => line.Contains(SaidToThem)), "What it says",
                () => string.Join(" | ", woken.Lines));

            var line = woken.Type("so what is on that picture?")!;
            read.Add((await chat.SayAsync(line,
                Call("AskToldPhoto", ("question", "What is in the picture?"), ("number", 1)))).Read);
            read.Add((await chat.DescribeViewAsync(View)).Read);
            read.Add((await chat.ShowPhotoAsync()).Read);
            read.Add((await chat.CallAsync(EyeCall.Picture)).Read);
        });

        AssertOnlyLookingGotIt(new LeakSearch(Night, photos.Place), manager, looking);
        var wake = string.Join('\n', manager.Requests.All.SelectMany(request => request.Parts.Values));
        Assert.Multiple(() =>
        {
            Assert.That(looking.FirstSightRequests.All, Is.Not.Empty, "the first word");
            Assert.That(looking.Requests.All, Has.Count.EqualTo(6), "a photo for each way but the raw one");
            Assert.That(wake, Does.Contain("This is a closer look at P1"));
            Assert.That(read[0], Does.Contain("The kept photo was read again"));
            Assert.That(read[1], Does.Contain("A person stands by a gate."));
            Assert.That(read[2], Does.StartWith("The photo was handed to the person's screen."));
            Assert.That(read[3], Does.Contain("Taken at ").And.Contain("Nothing was opened"));
        });
    }

    /// <summary>
    /// The Looking agent's model fails, answers something else or is too slow, at a movement and at a question. Each
    /// time the photo went to it and to nobody else, and the person hears that it wasn't read.
    /// </summary>
    [Test]
    public async Task WhenTheLookingModelFails_NoPhotoGoesToAnother([Values] LookingFault fault)
    {
        await using var eye = await StartInAnAlertAsync(picture: Night);
        using var photos = new PretendPhotos();
        var looking = MakeFailing(fault);
        var manager = new ScriptedModel
        {
            Usage = Small,
            Looking = looking
        };
        var settings = OnTwoModels();
        settings["PictureReading:OnePicture"] = "00:00:10";

        await BenchChat.RunAsync(manager, settings, photos, async chat =>
        {
            await using (var woken = await WokenChat.StartAsync(chat, eye))
            {
                await MoveAsync(eye);
                await UntilAsync(() => woken.Lines.Count > 0, "That it wasn't read");
            }

            var looked = looking.Requests.All.Count;
            Assert.That(looked, Is.Positive, "the look asked it");
            var told = await chat.DescribeViewAsync(View);
            Assert.That(looking.Requests.All, Has.Count.GreaterThan(looked), "and so did the question");
            Assert.That(told.Read, Does.Not.Contain("A person stands by a gate."));
        });

        AssertOnlyLookingGotIt(new LeakSearch(Night, photos.Place), manager, looking);
    }

    /// <summary>The Looking agent's model with this wrong with it, however often it is asked.</summary>
    private static ScriptedModel MakeFailing(LookingFault fault)
    {
        var never = new TaskCompletionSource().Task;
        var model = new ScriptedModel
        {
            Name = Sonnet,
            Usage = Small,
            BeforeFirstSight = fault switch
            {
                LookingFault.Fails => _ => throw new HttpRequestException("The model is away."),
                LookingFault.IsTooSlow => stop => never.WaitAsync(stop),
                _ => _ => Task.CompletedTask
            },
            Failure = fault is LookingFault.Fails ? () => new HttpRequestException("The model is away.") : null
        };
        // Far more than it is asked for; with no script left it would answer at once.
        for (var asked = 0; asked < 20 && fault is not LookingFault.Fails; asked++)
        {
            if (fault is LookingFault.IsTooSlow) model.AddHanging(never);
            else model.AddWords("I can't help with this picture.");
        }

        return model;
    }

    /// <summary>The settings of a chat whose Looking agent has a model of its own, one that gives places.</summary>
    private static Dictionary<string, string?> OnTwoModels()
    {
        var settings = Switches();
        settings["Llm:Profiles:sonnet:Provider"] = ScriptedProvider.ProviderName;
        settings["Agents:LookingAgent:Profile"] = "sonnet";
        settings["ModelPictures:sonnet:Places"] = "pixels";
        settings["ModelPictures:sonnet:LongestSide"] = "2576";
        settings["ModelPictures:sonnet:MostTokens"] = "4784";
        return settings;
    }

    /// <summary>What goes wrong with the Looking agent's model.</summary>
    public enum LookingFault
    {
        /// <summary>Nothing answers there.</summary>
        Fails,

        /// <summary>It answers that it won't.</summary>
        Refuses,

        /// <summary>It never answers.</summary>
        IsTooSlow
    }
}
