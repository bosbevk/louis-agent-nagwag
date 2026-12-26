using LouisAgent.Core.Agent;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Replay;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.Runs;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;

/// <summary>
/// An eval measures the agent a person talks to in the terminal. One script is typed into the terminal's own chat and
/// then played by the eval's player, and the model is sent the same requests, word for word, both times.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class SameRequestTests
{
    /// <summary>What he types into the terminal's chat, each order with its answer after it.</summary>
    private static readonly string[] Typed = ["pan to 15", "y", "tilt up 6", "n", "say good evening", "y"];

    /// <summary>The first order, as the player is told to give it.</summary>
    private static readonly EvalTurn Pan = Turn("pan to 15", EyeCall.Pan(15), ApprovalChoice.Approved);

    /// <summary>The second, which he says no to.</summary>
    private static readonly EvalTurn Tilt = Turn("tilt up 6", EyeCall.Tilt(6), ApprovalChoice.Rejected);

    /// <summary>The third, which the Eye refuses after his yes, since it may not speak in the state it is in.</summary>
    private static readonly EvalTurn Speak =
        Turn("say good evening", EyeCall.Speak("Good evening."), ApprovalChoice.Approved);

    /// <summary>What the terminal's chat sent the model.</summary>
    private KeptRequests _typed = null!;

    /// <summary>Types the script into the terminal's own chat, once for all the tests.</summary>
    [OneTimeSetUp]
    public async Task TypeTheScriptAsync()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        var model = Scripted();

        await BenchChat.TypeAsync(model, Typed);

        AssertPlayedOut(eye);
        _typed = model.Requests;
    }

    /// <summary>
    /// The player sends the model exactly what the terminal's chat does. The script really holds an answer, a no and
    /// the Eye's own refusal, so all three are among what is compared.
    /// </summary>
    [Test]
    public async Task ThePlayer_SendsWhatTheTerminalSends()
    {
        var (eye, played) = await PlayAsync(BenchChat.RunEngineAsync, Pan, Tilt, Speak);

        AssertPlayedOut(eye);
        Assert.That(_typed.FindDifferences(played), Is.Empty);
        Assert.That(played.All, Has.Count.EqualTo(6), "Each turn asks the model once, and once more after his answer.");
        var last = string.Join('\n', played.All[^1].Parts.Values);
        Assert.Multiple(() =>
        {
            Assert.That(last, Does.Contain("The camera now faces pan 15 and tilt 0 degrees."));
            Assert.That(last, Does.Contain("The person said no to this call, so it was not run."));
            Assert.That(last, Does.Contain("audio_speak isn't allowed while the camera is in Detection"));
            Assert.That(played.All[0].Parts["settings"], Does.Contain("maxOutputTokens"));
        });
    }

    /// <summary>
    /// The host a real eval runs on sends the same as the terminal too, so what it measures is the agent a person
    /// talks to.
    /// </summary>
    [Test]
    public async Task TheRealEvalsHost_SendsWhatTheTerminalSends()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        using var settings = new PersonsSettings(new Dictionary<string, string?>
        {
            [PersonsSettings.HashSetting] = await PersonsSettings.HashOfAsync(eye)
        });
        var model = Scripted();
        var script = new EvalConversation("the script", AimAngles.Home, [Pan, Tilt, Speak]);

        await new LiveBench(new ScriptedProvider(model)).RunAsync(eye, async (player, _, stopping) =>
        {
            // Recorded, as every play of a run is: that may change nothing of what is sent.
            using var recording = Recordings.Record(EvalRunRecord.Of([script], PlayedRuns.Noon), script.Id, 1);
            await player.PlayAsync(script, stopping);
        });

        AssertPlayedOut(eye);
        Assert.That(_typed.FindDifferences(model.Requests), Is.Empty);
    }

    /// <summary>A toolset the bench doesn't name brings its tools with it, and is seen.</summary>
    [Test]
    public async Task AnotherToolset_IsSeen()
    {
        var (_, played) = await PlayAsync(
            (model, run) => BenchChat.RunEngineAsync(model, [], ["skills", .. BenchComposition.Toolsets], run),
            Pan, Tilt, Speak);

        Assert.That(_typed.FindDifferences(played), Has.Some.StartsWith("request 1, tools:"));
    }

    /// <summary>A model told to think less is seen, in what its provider is handed and in the request.</summary>
    [Test]
    public async Task LessThinking_IsSeen()
    {
        var low = new Dictionary<string, string?> { ["Llm:Profiles:anthropic:Thinking"] = "low" };

        var (_, played) = await PlayAsync(
            (model, run) => BenchChat.RunEngineAsync(model, low, BenchComposition.Toolsets, run), Pan, Tilt, Speak);

        var differences = _typed.FindDifferences(played);
        Assert.Multiple(() =>
        {
            Assert.That(differences, Has.Some.StartsWith("the provider's settings:"));
            Assert.That(differences, Has.Some.StartsWith("request 1, settings:"));
        });
    }

    /// <summary>
    /// Another model, or the same one at another address, is seen in what its provider is handed. The requests
    /// themselves say neither.
    /// </summary>
    [TestCase("Model", "claude-another-one")]
    [TestCase("Endpoint", "http://127.0.0.1:1")]
    public async Task AnotherModel_IsSeen(string setting, string value)
    {
        var other = new Dictionary<string, string?> { [$"Llm:Profiles:anthropic:{setting}"] = value };

        var (_, played) = await PlayAsync(
            (model, run) => BenchChat.RunEngineAsync(model, other, BenchComposition.Toolsets, run), Pan, Tilt, Speak);

        Assert.That(_typed.FindDifferences(played),
            Has.Some.StartsWith("the provider's settings:").And.Some.Contains(value));
    }

    /// <summary>One other word in what he types is seen, in his own message.</summary>
    [Test]
    public async Task AnotherWord_IsSeen()
    {
        var turn = Pan with { Says = "turn to 15" };

        var (_, played) = await PlayAsync(BenchChat.RunEngineAsync, turn, Tilt, Speak);

        Assert.That(_typed.FindDifferences(played).FirstOrDefault(), Does.StartWith("request 1, message 1 (user):"));
    }

    /// <summary>A yes where he typed a no is seen, in what the model reads of that call.</summary>
    [Test]
    public async Task AYesForANo_IsSeen()
    {
        var yes = Turn(Tilt.Says, EyeCall.Tilt(6), ApprovalChoice.Approved);

        var (eye, played) = await PlayAsync(BenchChat.RunEngineAsync, Pan, yes, Speak);

        Assert.That(eye.Camera.Orders, Has.Count.EqualTo(2), "The tilt reached the head this time.");
        Assert.That(_typed.FindDifferences(played).FirstOrDefault(),
            Does.StartWith("request 4, message 7 (tool):").And.Contain("The person said no"));
    }

    /// <summary>A run that sent less is seen, and two that sent nothing prove nothing.</summary>
    [Test]
    public async Task AMissingRequest_IsSeen()
    {
        var (_, played) = await PlayAsync(BenchChat.RunEngineAsync, Pan, Tilt);

        Assert.Multiple(() =>
        {
            Assert.That(_typed.FindDifferences(played), Has.Some.StartsWith("the number of requests:"));
            Assert.That(new KeptRequests().FindDifferences(new KeptRequests()), Is.Not.Empty);
        });
    }

    /// <summary>
    /// Plays these turns with the eval's player on an Eye of its own, on the engine this gives, and hands back the Eye,
    /// stopped, and what the model was sent.
    /// </summary>
    private static async Task<(PretendEye Eye, KeptRequests Played)> PlayAsync(
        Func<ScriptedModel, Func<AgentEngine, PretendViewer, Task>, Task> runEngine, params EvalTurn[] turns)
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.SomeoneNoticed);
        var model = Scripted();
        var conversation = new EvalConversation("the script", AimAngles.Home, turns);

        await runEngine(model, (engine, viewer) =>
            new EvalPlayer(engine, eye, viewer, () => Task.CompletedTask).PlayAsync(conversation));

        return (eye, model.Requests);
    }

    /// <summary>A model that makes the script's three calls, and says it is done after each.</summary>
    private static ScriptedModel Scripted()
    {
        var model = new ScriptedModel();
        foreach (var turn in new[] { Pan, Tilt, Speak })
        {
            model.AddReply(turn.Calls.Single().Call.Written());
            model.AddDone();
        }

        return model;
    }

    /// <summary>One order of the script, with the one call that comes of it and his answer.</summary>
    private static EvalTurn Turn(string says, EyeCall call, ApprovalChoice answer) =>
        new(says, [new ExpectedCall(call, answer)], []);

    /// <summary>The script did what it should at the Eye: one turn, no tilt, and not a word spoken.</summary>
    private static void AssertPlayedOut(PretendEye eye) => Assert.Multiple(() =>
    {
        Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { new AimAngles(15, 0) }));
        Assert.That(eye.Speaker.Said, Is.Empty);
    });
}
