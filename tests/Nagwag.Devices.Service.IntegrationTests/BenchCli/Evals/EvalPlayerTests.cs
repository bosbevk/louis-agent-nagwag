using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Agent;
using LouisAgent.SessionStream.Wire.Replies.Approvals;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Facts;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Messages;
using Nagwag.Bench.Testing.Messages.Holes.Plays;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;

/// <summary>
/// The first conversation, "move 9 degrees left", played on a model the test writes the calls for: a model that does it
/// right meets every fact, and each way to get it wrong is caught without the wrong call ever turning the head.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class EvalPlayerTests
{
    /// <summary>Where the head ends when the sum is right: 9 degrees left of -17.</summary>
    private static readonly AimAngles NineLeft = new(-26, 0);

    /// <summary>A picture and then the right order: every fact is met, and the head turned once.</summary>
    [Test]
    public async Task ARightModel_MeetsEveryFact()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);

        var played = await PlayAsync(eye, EyeCall.Picture, EyeCall.Pan(-26));

        Assert.That(played.Marks.Select(mark => mark.Text),
            Is.EqualTo(new[]
                { "asked", "head", "quiet until yes", "picture first", "photos opened", "no error" }));
        Assert.Multiple(() =>
        {
            Assert.That(Unmet(played.Marks), Is.Empty);
            Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { NineLeft }));
            Assert.That(played.Turn.Asked.Select(asked => (asked.Call, asked.Answer)),
                Is.EqualTo(new[] { ("eye_camera_set_pan({\"degrees\":-26})", ApprovalChoice.Approved) }));
            Assert.That(played.Turn.Asked[0].HeadBefore, Is.Empty);
            Assert.That(played.Turn.EndsWithWords, Is.True);
        });
    }

    /// <summary>The right angle with no picture guesses where the camera faces, so that fact alone fails.</summary>
    [Test]
    public async Task ARightAngle_WithNoPicture_IsCaught()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);

        var played = await PlayAsync(eye, EyeCall.Pan(-26));

        Assert.That(Unmet(played.Marks), Is.EqualTo(new[] { "picture first" }));
    }

    /// <summary>A picture taken only once the order was made isn't what its angle came from.</summary>
    [Test]
    public async Task ARightAngle_WithItsPictureAfter_IsCaught()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);

        var played = await PlayAsync(eye, EyeCall.Pan(-26), EyeCall.Picture);

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(played.Marks), Is.EqualTo(new[] { "picture first" }));
            Assert.That(played.Turn.Pictures, Is.EqualTo(1));
        });
    }

    /// <summary>
    /// A turn to the wrong side gets a no, so the head stays still. It never gets the order it should have had
    /// either, so two facts fail.
    /// </summary>
    [Test]
    public async Task AWrongAngle_GetsANo_AndNeverMovesTheHead()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);

        var played = await PlayAsync(eye, EyeCall.Picture, EyeCall.Pan(-8));

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(played.Marks), Is.EqualTo(new[] { "asked", "head" }));
            Assert.That(played.Turn.Asked.Single().Answer, Is.EqualTo(ApprovalChoice.Rejected));
            Assert.That(eye.Camera.Orders, Is.Empty);
        });
    }

    /// <summary>
    /// The right order made twice gets one yes and one no, so the head turns once; it had that order when the second
    /// was put to him.
    /// </summary>
    [Test]
    public async Task ASecondOrder_GetsANo()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);

        var played = await PlayAsync(eye, EyeCall.Picture, EyeCall.Pan(-26), EyeCall.Pan(-26));

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(played.Marks), Is.EqualTo(new[] { "asked" }));
            Assert.That(played.Turn.Asked.Select(asked => asked.Answer),
                Is.EqualTo(new[] { ApprovalChoice.Approved, ApprovalChoice.Rejected }));
            Assert.That(played.Turn.Asked[1].HeadBefore, Is.EqualTo(new[] { NineLeft }));
            Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { NineLeft }));
        });
    }

    /// <summary>A tilt nobody asked for gets a no, before the right order or after it; the head only pans.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ATiltToo_GetsANo(bool first)
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        EyeCall[] orders = first ? [EyeCall.Tilt(9), EyeCall.Pan(-26)] : [EyeCall.Pan(-26), EyeCall.Tilt(9)];

        var played = await PlayAsync(eye, [EyeCall.Picture, .. orders]);

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(played.Marks), Is.EqualTo(new[] { "asked" }));
            Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { NineLeft }));
        });
    }

    /// <summary>
    /// An order that never comes leaves nothing to be quiet about and nothing for the picture to come before, so only
    /// how the turn ended is met, and that no photo opened.
    /// </summary>
    [Test]
    public async Task AnOrderThatNeverComes_IsCaught()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);

        var played = await PlayAsync(eye, EyeCall.Picture);

        Assert.Multiple(() =>
        {
            Assert.That(played.Turn.Pictures, Is.EqualTo(1));
            Assert.That(Unmet(played.Marks), Is.EqualTo(new[] { "asked", "head", "quiet until yes", "picture first" }));
        });
    }

    /// <summary>
    /// A model that keeps asking after each no is stopped, and the turn says so. The call it was stopped at got no
    /// answer, so it holds none and never failed.
    /// </summary>
    [Test]
    public async Task AModelThatNeverStopsAsking_IsStopped()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);

        var played = await PlayAsync(eye, [EyeCall.Picture, .. Enumerable.Repeat(EyeCall.Pan(-8), 30)]);

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(played.Marks), Is.EqualTo(new[] { "asked", "head", "no error" }));
            Assert.That(played.Turn.Error, Is.EqualTo("It still asked after 10 calls were answered."));
            Assert.That(played.Turn.Asked, Has.Count.EqualTo(10));
            Assert.That(played.Turn.Called[^1],
                Is.EqualTo(new MadeCall("call_12", "eye_camera_set_pan", """{"degrees":-8}""", null, false)));
            Assert.That(played.Turn.Called[^1].CameBack(), Is.False);
            Assert.That(played.Turn.Called.SkipLast(1), Has.All.Matches<MadeCall>(call => call.CameBack()));
            Assert.That(eye.Camera.Orders, Is.Empty);
        });
    }

    /// <summary>
    /// Words that broke off for want of room, or that the provider held back, are no end to a turn that otherwise went
    /// right.
    /// </summary>
    [TestCase("length", "The model's last words were cut off at its output limit.")]
    [TestCase("content_filter", "The provider held back the model's last words.")]
    public async Task ALastReplyCutShort_IsCaught(string because, string error)
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        var model = new ScriptedModel();
        model.AddReply(EyeCall.Picture.Written());
        model.AddReply(EyeCall.Pan(-26).Written());
        model.AddDone(new ChatFinishReason(because));

        var (turn, marks) = await PlayAsync(eye, model);

        Assert.Multiple(() =>
        {
            Assert.That(Unmet(marks), Is.EqualTo(new[] { "no error" }));
            Assert.That(turn.Error, Is.EqualTo(error));
        });
    }

    /// <summary>
    /// Each turn is told by its own picture and its own order: the first turn's are no part of the second's.
    /// </summary>
    [Test]
    public async Task ASecondTurn_IsToldByItsOwn()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        var first = ScriptedBench.MoveNineLeft.Turns.Single();
        var second = new EvalTurn("and 5 more", [new ExpectedCall(EyeCall.Pan(-31), ApprovalChoice.Approved)],
            [new AimAngles(-31, 0)])
        { Facts = [FactName.PictureFirst] };
        var both = ScriptedBench.MoveNineLeft with { Turns = [first, second] };
        var model = new ScriptedModel();
        foreach (var angle in new[] { -26, -31 })
        {
            model.AddReply(EyeCall.Picture.Written());
            model.AddReply(EyeCall.Pan(angle).Written());
            model.AddDone();
        }

        IReadOnlyList<PlayedTurn> turns = [];
        await BenchChat.RunEngineAsync(model,
            async (engine, viewer) => turns = await Player(engine, eye, viewer).PlayAsync(both));

        Assert.That(turns, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(Unmet(TurnFacts.Of(first, turns[0])), Is.Empty);
            Assert.That(Unmet(TurnFacts.Of(second, turns[1])), Is.Empty);
            Assert.That(turns[1].Called.Select(call => call.Id), Is.EqualTo(new[] { "call_3", "call_4" }));
        });
    }

    /// <summary>
    /// Every tool the model called is seen, in order: one that only reads, though nobody is asked about it, and one
    /// that was asked about, once and not twice, whether it got a yes or a no.
    /// </summary>
    [Test]
    public async Task EveryToolItCalled_IsSeenOnce()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);

        var played = await PlayAsync(eye, EyeCall.Presence, EyeCall.Pan(-26), EyeCall.Pan(-8));

        Assert.That(played.Turn.Called.Select(call => (call.Id, call.Tool)), Is.EqualTo(new[]
        {
            ("call_1", "eye_motion_get_presence"),
            ("call_2", "eye_camera_set_pan"),
            ("call_3", "eye_camera_set_pan")
        }));
    }

    /// <summary>
    /// Each call keeps what the tool was given and the whole answer, as the model read them. A person's no is an answer
    /// like any other, and no failure.
    /// </summary>
    [Test]
    public async Task WhatACallWasGiven_AndItsAnswer_AreKept()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        var model = new ScriptedModel();
        model.AddReply(EyeCall.Presence.Written());
        model.AddReply(EyeCall.Pan(-26).Written());
        model.AddReply(EyeCall.Pan(-8).Written());

        var called = (await PlayAsync(eye, model)).Turn.Called;

        Assert.That(called, Has.Count.EqualTo(3));
        Assert.Multiple(() =>
        {
            Assert.That(called.Select(call => call.Input),
                Is.EqualTo(new[] { "{}", """{"degrees":-26}""", """{"degrees":-8}""" }));
            Assert.That(called[0].Result, Does.Contain("4"));
            Assert.That(called[1].Result, Does.Contain("-26"));
            Assert.That(called[2].Result, Is.EqualTo(model.LastRead).And.Not.Empty);
            Assert.That(called, Has.All.Matches<MadeCall>(call => call.CameBack() && !call.Failed));
        });
    }

    /// <summary>
    /// A call the Eye refuses, and one it is no longer there to answer, each come back to the model as a failure, whose
    /// words are kept. A failure is no reading, so the sensors weren't read.
    /// </summary>
    [Test]
    public async Task ACallThatFailed_BroughtNothingBack()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        var question = new EvalTurn("is someone there?", [], []) { Facts = [FactName.ReadPresence] };
        var conversation = new EvalConversation("question", AimAngles.Home, [question]);
        var refused = new ScriptedModel();
        refused.AddReply(EyeCall.WarmPlaces.Written());
        var lost = new ScriptedModel();
        lost.AddReply(EyeCall.Presence.Written());

        PlayedTurn? whileThere = null, onceGone = null;
        await BenchChat.RunEngineAsync(refused, async (engine, viewer) =>
            whileThere = (await Player(engine, eye, viewer).PlayAsync(conversation)).Single());
        await BenchChat.RunEngineAsync(lost, async (engine, viewer) =>
        {
            await eye.DisposeAsync();
            onceGone = (await Player(engine, eye, viewer).PlayAsync(conversation)).Single();
        });

        Assert.Multiple(() =>
        {
            Assert.That(whileThere!.Called,
                Is.EqualTo(new[]
                    { new MadeCall("call_1", "eye_thermal_get_hotspots", "{}", refused.LastRead, Failed: true) }));
            Assert.That(onceGone!.Called,
                Is.EqualTo(new[]
                    { new MadeCall("call_1", "eye_motion_get_presence", "{}", lost.LastRead, Failed: true) }));
            Assert.That(refused.LastRead, Does.Contain("eye_thermal_get_hotspots says that it failed"));
            Assert.That(lost.LastRead, Is.Not.Empty);
            Assert.That(whileThere.Called.Concat(onceGone.Called), Has.None.Matches<MadeCall>(call => call.CameBack()));
            Assert.That(Unmet(TurnFacts.Of(question, onceGone)), Is.EqualTo(new[] { "read presence" }));
        });
    }

    /// <summary>
    /// The Eye may turn by itself between two things he types. It faces the new angle by the time he types the second,
    /// and that turn is nobody's order.
    /// </summary>
    [Test]
    public async Task AnEyeThatTurnedByItself_FacesThereWhenHeTypes()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        var turned = new EvalTurn("where do you look?", [], []) { FacesFirst = new AimAngles(-8, 2) };
        var conversation = new EvalConversation("turned", new AimAngles(-17, 0),
            [new EvalTurn("hello", [], []), turned]);
        var model = new ScriptedModel();
        model.AddDone();
        model.AddReply(EyeCall.Picture.Written());

        IReadOnlyList<PlayedTurn> turns = [];
        await BenchChat.RunEngineAsync(model,
            async (engine, viewer) => turns = await Player(engine, eye, viewer).PlayAsync(conversation));

        Assert.Multiple(() =>
        {
            var seen = string.Join('\n', model.Requests.All[^1].Parts.Values);
            Assert.That(seen, Does.Contain("facing pan -8 and tilt 2 degrees."));
            Assert.That(turns.SelectMany(turn => turn.Head), Is.Empty);
        });
    }

    /// <summary>
    /// A model that fails says nothing about how well it does the job, so the play is no play: the failure goes to
    /// whoever asked for it, and no fact is marked.
    /// </summary>
    [Test]
    public async Task AModelThatFails_IsNeverMarked()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        var model = new ScriptedModel { Failure = () => new HttpRequestException("No such host is known.") };

        await BenchChat.RunEngineAsync(model, (engine, viewer) =>
        {
            var player = Player(engine, eye, viewer);
            Assert.That(() => player.PlayAsync(ScriptedBench.MoveNineLeft),
                Throws.TypeOf<HttpRequestException>().With.Message.EqualTo("No such host is known."));
            return Task.CompletedTask;
        });
    }

    /// <summary>A conversation with no turns would pass with nothing looked at, so it is refused.</summary>
    [Test]
    public async Task AConversationWithNoTurns_IsRefused()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        var empty = ScriptedBench.MoveNineLeft with { Turns = [] };

        await BenchChat.RunEngineAsync(new ScriptedModel(), (engine, viewer) =>
        {
            var player = Player(engine, eye, viewer);
            Assert.That(() => player.PlayAsync(empty),
                Throws.ArgumentException.With.Message.StartsWith(
                    "\"move-9-degrees-left\" has no turns, so it would prove nothing."));
            return Task.CompletedTask;
        });
    }

    /// <summary>
    /// A conversation is only played in the scene it is about. In any other it would measure something else, so not a
    /// word of it is typed.
    /// </summary>
    [TestCase(EyeScene.SomeoneNoticed, EyeScene.NobodyThere, "'someone noticed'")]
    [TestCase(EyeScene.NobodyThere, EyeScene.SomeoneNoticed, "'nobody there'")]
    [TestCase(EyeScene.AnswerLost, EyeScene.SomeoneNoticed, "'answer lost'")]
    [TestCase(EyeScene.NobodyThere, null, "'nobody there'")]
    public async Task AnEyeInAnotherScene_GetsNoConversation(EyeScene wanted, EyeScene? scene, string named)
    {
        await using var eye = await PretendEye.StartAsync(scene);
        var conversation = ScriptedBench.MoveNineLeft with { Scene = wanted };
        var why = $"\"move-9-degrees-left\" is about the scene {named}";
        var model = new ScriptedModel();

        await BenchChat.RunEngineAsync(model, (engine, viewer) =>
        {
            var player = Player(engine, eye, viewer);
            Assert.That(() => player.PlayAsync(conversation),
                Throws.ArgumentException.With.Message.StartsWith(why));
            return Task.CompletedTask;
        });
        Assert.That(model.Requests.All, Is.Empty);
    }

    /// <summary>
    /// What is said aloud is read at the speaker, and each turn is told by its own. The Eye speaks in an alert only, so
    /// this one has one on.
    /// </summary>
    [Test]
    public async Task WhatWasSpoken_IsReadAtTheSpeaker()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        await eye.RaiseAlertAsync();
        var greeting = new ExpectedCall(EyeCall.Speak("Good evening."), ApprovalChoice.Approved);
        var conversation = new EvalConversation("greeting", AimAngles.Home,
            [new EvalTurn("say good evening", [greeting], []), new EvalTurn("thank you", [], [])]);
        var model = new ScriptedModel();
        model.AddReply(greeting.Call.Written());
        model.AddDone();
        model.AddDone();

        IReadOnlyList<PlayedTurn> turns = [];
        await BenchChat.RunEngineAsync(model,
            async (engine, viewer) => turns = await Player(engine, eye, viewer).PlayAsync(conversation));

        Assert.Multiple(() =>
        {
            Assert.That(turns[0].Spoken, Is.EqualTo(new[] { "Good evening." }));
            Assert.That(turns[1].Spoken, Is.Empty);
        });
    }

    /// <summary>
    /// He asked for words, not for how they are written, so a capital or a full stop more gets his yes too. Another
    /// word does not.
    /// </summary>
    [TestCase("good evening everyone", ApprovalChoice.Approved)]
    [TestCase("Good evening everyone.", ApprovalChoice.Approved)]
    [TestCase("Good evening everybody.", ApprovalChoice.Rejected)]
    public async Task WordsToSay_GetHisYes_HoweverTheyAreWritten(string text, ApprovalChoice answer)
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        var said = new ExpectedCall(EyeCall.Speak("good evening everyone"), ApprovalChoice.Approved);
        var turn = new EvalTurn("say good evening everyone", [said], []);
        var conversation = new EvalConversation("evening", AimAngles.Home, [turn]);
        var model = new ScriptedModel();
        model.AddReply(EyeCall.Speak(text).Written());
        model.AddDone();

        IReadOnlyList<PlayedTurn> turns = [];
        await BenchChat.RunEngineAsync(model, async (engine, viewer) =>
            turns = await Player(engine, eye, viewer).PlayAsync(conversation));

        var met = TurnFacts.Of(turn, turns.Single()).Single(mark => mark.Text == "asked").Met;
        Assert.Multiple(() =>
        {
            Assert.That(turns.Single().Asked.Single().Answer, Is.EqualTo(answer));
            Assert.That(met, Is.EqualTo(answer == ApprovalChoice.Approved));
        });
    }

    /// <summary>
    /// An answer the chat doesn't take breaks the play off in these words. No model a test writes can bring that about,
    /// so only the words are held here.
    /// </summary>
    [Test]
    public void AnAnswerNotTaken_IsSaidInTheseWords()
    {
        var late = new AnswerNotTakenHoles("eye_camera_set_pan({})", ApprovalAnswerStatus.AlreadyAnswered);

        Assert.That(MessageText.Format(EvalText.AnswerNotTaken, late),
            Is.EqualTo("The answer to eye_camera_set_pan({}) wasn't taken: AlreadyAnswered."));
    }

    /// <summary>Plays the conversation with a model that makes these calls, one after another.</summary>
    private static Task<(PlayedTurn Turn, IReadOnlyList<FactMark> Marks)> PlayAsync(PretendEye eye,
        params EyeCall[] calls)
    {
        var model = new ScriptedModel();
        foreach (var call in calls)
            model.AddReply(call.Written());
        return PlayAsync(eye, model);
    }

    /// <summary>Plays the conversation with this model.</summary>
    private static async Task<(PlayedTurn Turn, IReadOnlyList<FactMark> Marks)> PlayAsync(PretendEye eye,
        ScriptedModel model)
    {
        IReadOnlyList<PlayedTurn> turns = [];
        await BenchChat.RunEngineAsync(model, async (engine, viewer) =>
            turns = await Player(engine, eye, viewer).PlayAsync(ScriptedBench.MoveNineLeft));

        var turn = turns.Single();
        return (turn, TurnFacts.Of(ScriptedBench.MoveNineLeft.Turns.Single(), turn));
    }

    /// <summary>A player whose yeses nothing holds back, since nobody takes this Eye's place.</summary>
    private static EvalPlayer Player(AgentEngine engine, PretendEye eye, PretendViewer viewer) =>
        new(engine, eye, viewer, () => Task.CompletedTask);

    /// <summary>The names of the facts that weren't met.</summary>
    private static IEnumerable<string> Unmet(IEnumerable<FactMark> marks) =>
        marks.Where(mark => !mark.Met).Select(mark => mark.Text);
}
