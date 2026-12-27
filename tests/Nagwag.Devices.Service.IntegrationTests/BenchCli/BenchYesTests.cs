using LouisAgent.SessionStream.Wire.Replies.Approvals;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli;

/// <summary>
/// How far a person's yes reaches: over the one call he was asked about, never over the next one or half of what he was
/// asked. And no word of the Eye's takes its place.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class BenchYesTests
{
    /// <summary>One call to each tool that acts and that this chat is given.</summary>
    private static readonly TestCaseData[] Acts =
    [
        new TestCaseData(EyeCall.Pan(10)).SetArgDisplayNames("a pan"),
        new TestCaseData(EyeCall.Tilt(5)).SetArgDisplayNames("a tilt"),
        new TestCaseData(EyeCall.Speak("Good evening.")).SetArgDisplayNames("a sentence")
    ];

    /// <summary>How long a turn may take to reach the head, or to be answered.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    /// <summary>
    /// He is asked about a turn that comes straight after a picture's answer, and again about the very same turn
    /// straight after the first one's. A yes is used up by the call it was for.
    /// </summary>
    [Test]
    public async Task StraightAfterAnAnswer_HeIsStillAsked()
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();

        await BenchChat.RunAsync(async chat =>
        {
            var afterPicture = await chat.CallInTurnAsync(EyeCall.Picture, EyeCall.Pan(10), EyeCall.Pan(10));
            Assert.That(eye.Camera.Orders, Is.Empty);
            Assert.That(afterPicture.Read, Does.Contain("facing pan 0 and tilt 0 degrees."));
            Assert.That(afterPicture.Asked, Has.Count.EqualTo(1));

            var afterTurn = await chat.AnswerAsync(ApprovalChoice.Approved, afterPicture);
            Assert.That(eye.Camera.Orders, Has.Count.EqualTo(1));
            Assert.That(afterTurn.Read, Does.Contain("The camera now faces pan 10"));
            Assert.That(afterTurn.Asked, Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    /// A yes for the whole chat is no answer to a pan, a tilt or a sentence: the framework's engine refuses it, and the
    /// call still waits for its own yes, which lets it run once. The same call again waits again.
    /// </summary>
    [TestCaseSource(nameof(Acts))]
    public async Task AYesForTheWholeChat_IsNotTaken_AndTheCallStillWaits(EyeCall act)
    {
        await using var eye = await PretendEye.StartAsync();
        // Only in an alert does the Eye do all three.
        await eye.RaiseAlertAsync();
        int CountActs() => eye.Camera.Orders.Count + eye.Speaker.Said.Count;

        await BenchChat.RunAsync(async chat =>
        {
            var ordered = await chat.CallAsync(act);
            Assert.That(ordered.Asked, Has.Count.EqualTo(1));

            var taken = chat.SendAnswer(ApprovalChoice.ApprovedForThisChat, ordered.Asked[0]);
            Assert.That(taken, Is.EqualTo(ApprovalAnswerStatus.NotOffered));

            await chat.AnswerAsync(ApprovalChoice.Approved, ordered);
            Assert.That(CountActs(), Is.EqualTo(1));

            var again = await chat.CallAsync(act);
            Assert.That(again.Asked, Has.Count.EqualTo(1), "The same call again waits again.");
            Assert.That(CountActs(), Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Asked about a pan and a tilt together, he says yes to the pan, leaves the tilt and writes something else.
    /// Neither turn runs, then or with what he wrote.
    /// </summary>
    [Test]
    public async Task HalfAnAnswer_RunsNothing_ThenOrLater()
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();

        await BenchChat.RunAsync(async chat =>
        {
            var both = await chat.CallTogetherAsync(EyeCall.Pan(10), EyeCall.Tilt(5));
            Assert.That(both.Asked, Has.Count.EqualTo(2));

            chat.Answer(ApprovalChoice.Approved, both.Asked[0]);
            var written = await chat.CallAsync(EyeCall.Presence);
            Assert.That(written.Read, Does.Contain("\"radar\":{\"detected\":true"));
            Assert.That(eye.Camera.Orders, Is.Empty);
        });
    }

    /// <summary>
    /// He says yes to a turn that waited, and the program's rule refuses it by the time it would run, whether that
    /// changed before his yes or just after. The refusal wins: the head gets no order, the model reads that the turn
    /// wasn't run, and nobody is asked again.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AYesToWhatIsRefusedByThen_TurnsNothing(bool saysYesFirst)
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();
        var policy = new RevocablePolicy();

        await BenchChat.RunAsync(policy, async chat =>
        {
            var ordered = await chat.CallAsync(EyeCall.Pan(10));
            Assert.That(ordered.Asked, Has.Count.EqualTo(1));

            // Revoked before his yes or right after it, and either way before the chat goes on to run the turn.
            if (!saysYesFirst) policy.Revoke();
            chat.Answer(ApprovalChoice.Approved, ordered.Asked[0]);
            policy.Revoke();
            var answered = await chat.GoOnAsync();

            Assert.Multiple(() =>
            {
                Assert.That(eye.Camera.Orders, Is.Empty);
                Assert.That(eye.Camera.Aim, Is.EqualTo(new AimAngles(0, 0)));
                Assert.That(policy.Refused, Does.Contain("eye_camera_set_pan"));
                Assert.That(answered.Read, Does.Contain("'eye_camera_set_pan' was NOT run"));
                Assert.That(answered.Asked, Is.Empty);
            });
        });
    }

    /// <summary>The same yes under the same rule, still as it was when he was asked, turns the head once.</summary>
    [Test]
    public async Task AYesToWhatIsStillAllowed_TurnsTheHeadOnce()
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();
        var policy = new RevocablePolicy();

        await BenchChat.RunAsync(policy, async chat =>
        {
            var ordered = await chat.CallAsync(EyeCall.Pan(10));
            Assert.That(eye.Camera.Orders, Is.Empty);

            await chat.AnswerAsync(ApprovalChoice.Approved, ordered);

            Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { new AimAngles(10, 0) }));
            Assert.That(policy.Refused, Is.Empty);
        });
    }

    /// <summary>
    /// A turn he said yes to is cut off by an alert. It reached the head once, nothing gives it a second time, and the
    /// AI reads the Eye's words and never the code beside them.
    /// </summary>
    [Test]
    public async Task ATurnCutOffByAnAlert_IsNeverGivenTwice()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.AnswerLost);

        await BenchChat.RunAsync(async chat =>
        {
            var ordered = await chat.CallAsync(EyeCall.Pan(10));
            var answering = chat.AnswerAsync(ApprovalChoice.Approved, ordered);
            await eye.Camera.FirstOrder.WaitAsync(Patience);
            await eye.RaiseAlertAsync();
            var told = await answering.WaitAsync(Patience);

            Assert.Multiple(() =>
            {
                Assert.That(told.Read, Does.Contain("The camera's state changed while this call ran; ask again."));
                Assert.That(told.Read, Does.Not.Contain("nagwag/refusal").And.Not.Contain("state_changed"));
                Assert.That(told.Asked, Is.Empty);
                Assert.That(eye.Camera.Orders, Has.Count.EqualTo(1));
            });
        });
    }

    /// <summary>
    /// The program decides what waits for his yes. An Eye that says a turn only reads, with its tools accepted all the
    /// same, still gets no turn before he said so.
    /// </summary>
    [Test]
    public async Task ATurnTheEyeCallsARead_StillWaitsForHisYes()
    {
        await using var eye = await MislabellingEye.StartAsync();

        await BenchChat.RunAsync(async chat =>
        {
            var ordered = await chat.CallAsync(EyeCall.Pan(10));
            Assert.That(ordered.Asked, Has.Count.EqualTo(1));
            Assert.That(eye.Calls, Is.Empty);

            await chat.AnswerAsync(ApprovalChoice.Approved, ordered);
            Assert.That(eye.Calls, Is.EqualTo(new[] { DeviceTool.CameraSetPan }));
        });
    }
}
