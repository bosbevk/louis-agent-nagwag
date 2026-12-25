using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing;

/// <summary>
/// Whatever the model does, one message the person types has one new picture read. A sign that says "look again" or a
/// model that isn't sure can send no second one, and the person gets another look by asking again.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class OneReadingAMessageTests
{
    /// <summary>How the answer starts that a second call of the same message gets.</summary>
    private const string Refused = "No new picture was taken and none was sent. Only one picture is read for each ";

    /// <summary>What stands in the answer of a photo that was read.</summary>
    private const string WasRead = "Another model read that photo";

    /// <summary>What the reader answers.</summary>
    private static readonly string Answer = ScriptedBench.Readings["what-do-you-see"];

    /// <summary>The setting that lets a picture go to a model, turned on.</summary>
    private static Dictionary<string, string?> SwitchedOn => new() { [PictureConsent.Setting] = "true" };

    /// <summary>
    /// A model that looks a second time while it answers one message gets a refusal, and nothing more is taken, shown
    /// or read.
    /// </summary>
    [Test]
    public async Task ASecondLook_InOneMessage_IsRefused()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        using var photos = new PretendPhotos();
        var model = new ScriptedModel();
        model.AddReply(ViewCall.Written());
        model.AddWords(Answer);
        model.AddReply(ViewCall.Written());

        await BenchChat.RunAsync(model, SwitchedOn, photos, async chat =>
        {
            var told = await chat.CallInTurnAsync();

            Assert.Multiple(() =>
            {
                Assert.That(told.Read, Does.StartWith(Refused));
                Assert.That(eye.Camera.Taken, Has.Count.EqualTo(1));
                Assert.That(photos.Viewer.Given, Has.Count.EqualTo(1));
                Assert.That(CountReadings(model), Is.EqualTo(1));
            });
        });
    }

    /// <summary>Two looks asked for in one reply come to one reading and one refusal.</summary>
    [Test]
    public async Task TwoLooks_InOneReply_AreOneReading()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        using var photos = new PretendPhotos();
        var model = new ScriptedModel();
        model.AddReply(ViewCall.Written(), ViewCall.Written());
        model.AddWords(Answer);

        await BenchChat.RunAsync(model, SwitchedOn, photos, async chat =>
        {
            await chat.CallInTurnAsync();

            var last = string.Join('\n', model.Requests.All[^1].Parts.Values);
            Assert.Multiple(() =>
            {
                Assert.That(last.Split(WasRead), Has.Length.EqualTo(2), "one reading");
                Assert.That(last.Split(Refused), Has.Length.EqualTo(2), "one refusal");
                Assert.That(eye.Camera.Taken, Has.Count.EqualTo(1));
                Assert.That(photos.Viewer.Given, Has.Count.EqualTo(1));
                Assert.That(CountReadings(model), Is.EqualTo(1));
            });
        });
    }

    /// <summary>
    /// A yes to a turn of the camera is an answer and no new message, so "look left, then right" gets one reading.
    /// </summary>
    [Test]
    public async Task AYesInBetween_GivesNoSecondReading()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        using var photos = new PretendPhotos();
        var model = new ScriptedModel();
        model.AddReply(ViewCall.Written());
        model.AddWords(Answer);
        model.AddReply(EyeCall.Pan(-10).Written());
        model.AddReply(ViewCall.Written());

        await BenchChat.RunAsync(model, SwitchedOn, photos, async chat =>
        {
            var waiting = await chat.CallInTurnAsync();
            Assert.That(waiting.Asked, Has.Count.EqualTo(1), "the turn waits");

            var told = await chat.AnswerAsync(ApprovalChoice.Approved, waiting);

            Assert.Multiple(() =>
            {
                Assert.That(eye.Camera.Orders, Has.Count.EqualTo(1), "the camera turned");
                Assert.That(told.Read, Does.StartWith(Refused));
                Assert.That(eye.Camera.Taken, Has.Count.EqualTo(1));
                Assert.That(CountReadings(model), Is.EqualTo(1));
            });
        });
    }

    /// <summary>
    /// The person sits at the terminal's own chat, the one the program opens, and asks twice. Each message has its own
    /// picture read, and the second look within the first is refused.
    /// </summary>
    [Test]
    public async Task InTheTerminalsChat_EachMessageHasItsOwn()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        using var photos = new PretendPhotos();
        var model = new ScriptedModel();
        model.AddReply(ViewCall.Written());
        model.AddWords(Answer);
        model.AddReply(ViewCall.Written());
        model.AddWords("A dog was seen.");
        model.AddReply(ViewCall.Written());
        model.AddWords(Answer);

        await BenchChat.TypeAsync(model, SwitchedOn, photos, "what do you see?", "and now?");

        var last = string.Join('\n', model.Requests.All[^1].Parts.Values);
        Assert.Multiple(() =>
        {
            Assert.That(last.Split(WasRead), Has.Length.EqualTo(3), "a reading for each message");
            Assert.That(last.Split(Refused), Has.Length.EqualTo(2), "one refusal");
            Assert.That(eye.Camera.Taken, Has.Count.EqualTo(2));
            Assert.That(photos.Viewer.Given, Has.Count.EqualTo(2));
            Assert.That(CountReadings(model), Is.EqualTo(2));
        });
    }

    /// <summary>
    /// The evals play a person who types several messages, and each of them has its own reading there too, or an eval
    /// would measure a chat that nobody has. A second play of the same conversation has its own as well.
    /// </summary>
    [Test]
    public async Task InAnEval_EachMessageHasItsOwn()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        var kept = ScriptedBench.Find("what-do-you-see");
        var asksTwice = kept with { Turns = [.. kept.Turns, .. kept.Turns] };
        var model = new ScriptedModel();
        for (var message = 0; message < 4; message++)
        {
            model.AddReply(ViewCall.Written());
            model.AddWords(Answer);
            model.AddWords("A dog was seen.");
        }

        List<PlayedTurn> played = [];
        await BenchChat.RunEngineAsync(model, SwitchedOn, BenchComposition.Toolsets, async (engine, viewer) =>
        {
            var player = new EvalPlayer(engine, eye, viewer, () => Task.CompletedTask);
            played.AddRange(await player.PlayAsync(asksTwice));
            played.AddRange(await player.PlayAsync(asksTwice));
        });

        Assert.That(played.Select(turn => turn.Called.Single().Result), Is.All.Contain(WasRead));
        Assert.That(played, Has.Count.EqualTo(4));
    }

    /// <summary>How many requests to read a picture the model got: those that offer it no tools.</summary>
    private static int CountReadings(ScriptedModel model) =>
        model.Requests.All.Count(request => request.Parts["tools"].Length == 0);
}
