using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Testing.Awake;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Contract.Aim;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.AwakeStage;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Showing.MovementStage;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.Lanes;

/// <summary>
/// What the Manager's two lanes may do to each other, beside a whole chat and a whole pretend Eye: nothing. What ends
/// one leaves the other as it was, and the chat hears of a warning only with the person's next line.
/// </summary>
[Category("Integration")]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
[NonParallelizable]
public class TwoLanesTests
{
    private const string Asked = "how is it there?";
    private const string Answered = "All is well.";

    private readonly TaskCompletionSource _sign = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Somebody comes and then climbs in while an answer runs. The Manager is woken for one thing at a time, the
    /// answer's conversation has none of it, and the next line brings both warnings in their order.
    /// </summary>
    [Test]
    public Task WarningsBesideAnAnswer_ReachTheChatWithTheNextLine_InOrder() => RunAsync(async (eye, chat, stage) =>
    {
        var answer = await AskAsync(chat, stage);
        await MoveAsync(eye, () => stage.Lane.Asked.Count == 1, movement: 1);
        stage.Lane.Seen = OneMan("climbs through the window");
        // The radar's yes is news again ten seconds after its last one.
        await PassAsksAsync(eye, 9);
        await MoveAsync(eye);
        var whileHeld = stage.Lane.Asked.Count;
        stage.Lane.Release();
        await UntilAsync(() => stage.Lane.Asked.Count >= 2 &&
                               stage.Woken.Lines.Any(line => line.Contains(WokenLane.SaidNext)), "Both warnings",
            () => $"{stage.Lane.Asked.Count} wakes: {string.Join(" | ", stage.Woken.Lines)}");
        var wasOpen = !answer.IsCompleted;
        _sign.SetResult();
        await answer;
        var told = stage.Woken.Lines;
        await chat.SayAsync(stage.Woken.Type("and now?")!);

        var typed = stage.Model.Requests.All.Select(request => string.Join('\n', request.Parts.Values)).ToList();
        var order = new[] { Asked, Answered, WordsOf(told[0]), WokenLane.SaidNext, "and now?" }
            .Select(words => typed[1].LastIndexOf(words, StringComparison.Ordinal)).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(wasOpen, Is.True, "the answer ran all along");
            Assert.That((whileHeld, stage.Lane.Most), Is.EqualTo((1, 1)));
            Assert.That(typed[0], Does.Not.Contain(WordsOf(told[0])));
            Assert.That(order, Is.Ordered.And.All.GreaterThanOrEqualTo(0),
                $"{string.Join(" | ", told)}\n{typed[1]}");
            Assert.That(stage.Lane.Asked, Has.None.Contains(Asked).And.None.Contains(Answered));
        });
    });

    /// <summary>
    /// Quiet, and the end of the listening, break the woken Manager off at once and nothing of it is told. The answer
    /// that runs comes all the same, and so does the next one.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public Task WhatEndsTheWokenLane_LeavesTheAnswer(bool byQuiet) => RunAsync(async (eye, chat, stage) =>
    {
        var answer = await AskAsync(chat, stage);
        await MoveAsync(eye, () => stage.Lane.Asked.Count == 1, movement: 1);
        if (byQuiet) stage.Woken.Type("quiet");
        else await stage.Woken.DisposeAsync();
        await UntilAsync(() => stage.Lane.BrokenOff == 1, "The end of the woken turn");
        stage.Lane.Release();
        var wasOpen = !answer.IsCompleted;
        _sign.SetResult();
        await answer;
        await chat.SayAsync("and now?");

        Assert.Multiple(() =>
        {
            Assert.That(wasOpen, Is.True);
            Assert.That(stage.Model.Requests.All, Has.Count.EqualTo(2));
            Assert.That(stage.Model.Requests.All[1].Parts.Values, Has.Some.Contains(Answered));
            Assert.That(stage.Woken.Lines, Has.None.Contains(WokenLane.Said));
        });
    });

    /// <summary>The person stops an answer, and the watch still tells of who came.</summary>
    [Test]
    public Task StoppingAnAnswer_LeavesTheWatch() => RunAsync(async (eye, chat, stage) =>
    {
        await MoveAsync(eye, () => stage.Lane.Asked.Count == 1, movement: 1);
        await chat.StopAsync(Asked);
        stage.Lane.Release();
        await UntilAsync(() => stage.Woken.Lines.Any(line => line.Contains(WokenLane.Said)), "The warning");

        Assert.That(stage.Lane.BrokenOff, Is.Zero);
    });

    /// <summary>
    /// A warning that comes while a turn of the camera waits for a yes answers nothing: the camera stays still, and the
    /// person's own yes then turns it once.
    /// </summary>
    [Test]
    public Task AWarningAtAQuestion_LeavesItThePersons() => RunAsync(async (eye, chat, stage) =>
    {
        var waiting = await chat.SayAsync(Asked, EyeCall.Pan(10).Written());
        stage.Lane.Release();
        await MoveAsync(eye, () => stage.Woken.Lines.Count >= 1, movement: 1);
        var turnedByItself = eye.Camera.Orders.Count;
        await chat.AnswerAsync(ApprovalChoice.Approved, waiting);

        Assert.Multiple(() =>
        {
            Assert.That(waiting.Asked, Has.Count.EqualTo(1));
            Assert.That(turnedByItself, Is.Zero);
            Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { new AimAngles(10, 0) }));
        });
    });

    /// <summary>Runs this on an Eye, a chat and what the program starts beside it, with the woken lane held.</summary>
    private static async Task RunAsync(Func<PretendEye, BenchChat, Stage, Task> test)
    {
        await using var eye = await StartInAnAlertAsync();
        using var photos = new PretendPhotos();
        var lane = new WokenLane();
        var model = new ScriptedModel
        {
            Usage = Small,
            Standing = lane.Answer
        };
        await BenchChat.RunAsync(model, Switches(), photos, async chat =>
        {
            await using var woken = await WokenChat.StartAsync(chat, eye);
            await test(eye, chat, new Stage(model, lane, woken));
        });
    }

    /// <summary>The person asks something, whose answer waits for the sign.</summary>
    private async Task<Task<CallOutcome>> AskAsync(BenchChat chat, Stage stage)
    {
        stage.Model.AddWords(Answered, _sign.Task);
        var answer = chat.SayAsync(stage.Woken.Type(Asked)!);
        await UntilAsync(() => stage.Model.Requests.All.Count == 1, "The question at the model");
        return answer;
    }

    /// <summary>What a line says, without its time and its offer.</summary>
    private static string WordsOf(string line) => line[(line.IndexOf("  ", StringComparison.Ordinal) + 2)..]
        .Replace(Offer, "").Trim();

    /// <summary>What a test has beside its chat.</summary>
    /// <param name="Model">The model, whose script and requests are the typed lane's.</param>
    /// <param name="Lane">The other lane.</param>
    /// <param name="Woken">What the program starts beside the chat.</param>
    private sealed record Stage(ScriptedModel Model, WokenLane Lane, WokenChat Woken);
}
