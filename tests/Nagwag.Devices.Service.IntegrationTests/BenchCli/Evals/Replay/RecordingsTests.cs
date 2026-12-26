using LouisAgent.Core.Llm.Replay;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Replay;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.Runs;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Replay;

/// <summary>
/// A chat in which a person said yes is recorded and played back. Every answer then comes from the recording, so no
/// model is asked, and a yes that is given again never reaches the Eye.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class RecordingsTests
{
    /// <summary>
    /// Three orders: one he says yes to, one he says no to, and one the Eye itself refuses after his yes.
    /// </summary>
    private static readonly EvalConversation Script = new("the-script", AimAngles.Home,
    [
        Turn("pan to 15", EyeCall.Pan(15), ApprovalChoice.Approved),
        Turn("tilt up 6", EyeCall.Tilt(6), ApprovalChoice.Rejected),
        Turn("say good evening", EyeCall.Speak("Good evening."), ApprovalChoice.Approved)
    ]);

    /// <summary>The run its recordings go by.</summary>
    private static readonly EvalRunRecord Run = EvalRunRecord.Of([Script], PlayedRuns.Noon);

    /// <summary>The person's settings, whose folder the recordings are in.</summary>
    private PersonsSettings _settings = null!;

    /// <summary>What happened while it was recorded, turn by turn.</summary>
    private IReadOnlyList<PlayedTurn> _recorded = [];

    /// <summary>
    /// Plays the script once with a scripted model and records it, and sees that it did what it should.
    /// </summary>
    [SetUp]
    public async Task RecordTheScriptAsync()
    {
        await using (var eye = await PretendEye.StartAsync())
            _settings = ScriptedBench.Accepted(await PersonsSettings.HashOfAsync(eye));

        var model = new ScriptedModel();
        model.AddReply(EyeCall.Picture.Written());
        foreach (var turn in Script.Turns)
        {
            model.AddReply(turn.Calls.Single().Call.Written());
            model.AddDone();
        }

        (var watched, _recorded) = await PlayAsync(model, () => Recordings.Record(Run, Script.Id, 1));

        // What is played back below did happen here: a picture, a turn of the head and seven requests.
        Assert.That(watched.Camera.Orders, Is.EqualTo(new[] { new AimAngles(15, 0) }));
        Assert.That(watched.Camera.Taken, Has.Count.EqualTo(1));
        Assert.That(model.Requests.All, Has.Count.EqualTo(7));
    }

    /// <summary>Lets the person's settings go, and the recordings with them.</summary>
    [TearDown]
    public void ForgetTheSettings() => _settings.Dispose();

    /// <summary>
    /// Played back, the chat goes just as it went, his yes, his no and the Eye's refusal among it. The model hears
    /// nothing, and the new Eye takes no picture, turns no head and says no word.
    /// </summary>
    [Test]
    public async Task AChatWithAYesInIt_IsPlayedBack_WithNothingAskedAndNothingMoved()
    {
        var silent = ScriptedBench.Silent();

        var (eye, again) = await PlayAsync(silent, () => Recordings.PlayBack(Run, Script.Id, 1));

        Assert.That(again, Has.Count.EqualTo(3));
        Assert.Multiple(() =>
        {
            Assert.That(silent.Requests.All, Is.Empty);
            Assert.That(eye.Camera.Orders, Is.Empty);
            Assert.That(eye.Camera.Taken, Is.Empty);
            Assert.That(eye.Speaker.Said, Is.Empty);
            Assert.That(again.SelectMany(turn => turn.Asked).Select(asked => asked.Answer),
                Is.EqualTo(new[] { ApprovalChoice.Approved, ApprovalChoice.Rejected, ApprovalChoice.Approved }));
            Assert.That(again.SelectMany(turn => turn.Called),
                Is.EqualTo(_recorded.SelectMany(turn => turn.Called)).And.Some.Matches<MadeCall>(call => call.Failed));
            Assert.That(again.Zip(_recorded).Select(pair => pair.First.WentAs(pair.Second)), Is.All.True);
        });
    }

    /// <summary>
    /// Each play has a recording of its own. One that was never recorded isn't played back from another's, and the
    /// model isn't asked in its place.
    /// </summary>
    [Test]
    public void APlayThatWasNeverRecorded_AsksNobody()
    {
        var silent = ScriptedBench.Silent();

        Assert.That(() => PlayAsync(silent, () => Recordings.PlayBack(Run, Script.Id, 2)),
            Throws.TypeOf<ModelReplayMissException>());
        Assert.That(silent.Requests.All, Is.Empty);
    }

    /// <summary>
    /// Plays the script on an Eye of its own, on the host a real eval runs on, inside this recording.
    /// </summary>
    private static async Task<(PretendEye Eye, IReadOnlyList<PlayedTurn> Played)> PlayAsync(ScriptedModel model,
        Func<IDisposable> recording)
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        IReadOnlyList<PlayedTurn> played = [];

        await new LiveBench(new ScriptedProvider(model)).RunAsync(eye, async (player, _, stopping) =>
        {
            using var held = recording();
            played = await player.PlayAsync(Script, stopping);
        });

        return (eye, played);
    }

    /// <summary>One order of the script, with the one call that comes of it and his answer.</summary>
    private static EvalTurn Turn(string says, EyeCall call, ApprovalChoice answer) =>
        new(says, [new ExpectedCall(call, answer)], []);
}
