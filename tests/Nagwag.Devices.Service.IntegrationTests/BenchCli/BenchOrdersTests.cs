using LouisAgent.Core.Mcp;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Chat;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli;

/// <summary>
/// What becomes of an order to the Eye once the person has answered: it reaches the part once, or it doesn't and the
/// model reads why. What reached a part is counted at the part, never taken from an answer.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class BenchOrdersTests
{
    /// <summary>What every failure of a tool that did answer opens with.</summary>
    private const string Failed = "says that it failed";

    /// <summary>The longest text the Eye takes, whose last words stand nowhere else in it.</summary>
    private static readonly string LongestText =
        $"{string.Concat(Enumerable.Repeat("Wait here, please. ", 10))}Thank you.";

    /// <summary>
    /// The bench's own waits, cut short, so a test can outwait an answer. The call's stays the longer, as the framework
    /// wants it.
    /// </summary>
    private static readonly Dictionary<string, string?> ShortWaits = new()
    {
        [$"{McpServerLimits.Section}:{nameof(McpServerLimits.ConnectTimeout)}"] = "00:00:01",
        [$"{McpServerLimits.Section}:{nameof(McpServerLimits.CallTimeout)}"] = "00:00:02"
    };

    /// <summary>
    /// A pan waits for his yes and then reaches the head once, with that angle and the tilt it had. The answer gives
    /// where the head really stopped, not what was ordered.
    /// </summary>
    [Test]
    public async Task APan_ReachesTheHeadOnce_AfterHisYes()
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();
        await eye.Camera.FaceAsync(new AimAngles(20, -7));
        eye.Camera.StopsAt = new AimAngles(11, -6);

        await BenchChat.RunAsync(async chat =>
        {
            var ordered = await chat.CallAsync(EyeCall.Pan(10));
            Assert.That(eye.Camera.Orders, Is.Empty);
            AssertAsked(ordered, "eye_camera_set_pan({\"degrees\":10})");

            var turned = await chat.AnswerAsync(ApprovalChoice.Approved, ordered);
            Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { new AimAngles(10, -7) }));
            Assert.That(turned.Read, Does.Contain("The camera now faces pan 11 and tilt -6 degrees."));
        });
    }

    /// <summary>A tilt does as a pan does, and keeps the pan the head had.</summary>
    [Test]
    public async Task ATilt_ReachesTheHeadOnce_AfterHisYes()
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();
        await eye.Camera.FaceAsync(new AimAngles(20, -7));
        eye.Camera.StopsAt = new AimAngles(21, -16);

        await BenchChat.RunAsync(async chat =>
        {
            var ordered = await chat.CallAsync(EyeCall.Tilt(-17));
            Assert.That(eye.Camera.Orders, Is.Empty);
            AssertAsked(ordered, "eye_camera_set_tilt({\"degrees\":-17})");

            var turned = await chat.AnswerAsync(ApprovalChoice.Approved, ordered);
            Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { new AimAngles(20, -17) }));
            Assert.That(turned.Read, Does.Contain("The camera now faces pan 21 and tilt -16 degrees."));
        });
    }

    /// <summary>
    /// The longest text the Eye takes is put to him whole, and after his yes it is heard once, word for word.
    /// </summary>
    [Test]
    public async Task ASentence_IsHeardOnce_WordForWord_AfterHisYes()
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.RaiseAlertAsync();

        await BenchChat.RunAsync(async chat =>
        {
            Assert.That(LongestText, Has.Length.EqualTo(200));
            var ordered = await chat.CallAsync(EyeCall.Speak(LongestText));
            Assert.That(eye.Speaker.Said, Is.Empty);
            AssertAsked(ordered, $"eye_audio_speak({{\"text\":\"{LongestText}\"}})");

            var spoken = await chat.AnswerAsync(ApprovalChoice.Approved, ordered);
            Assert.That(eye.Speaker.Said.Select(said => said.Text), Is.EqualTo(new[] { LongestText }));
            Assert.That(spoken.Read, Does.Contain("The utterance was said in full."));
        });
    }

    /// <summary>After his no the head gets no order, and the model reads that it was he who said so.</summary>
    [Test]
    public async Task AfterHisNo_NothingReachesTheHead()
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();

        await BenchChat.RunAsync(async chat =>
        {
            var ordered = await chat.CallAsync(EyeCall.Pan(10));
            AssertAsked(ordered, "eye_camera_set_pan({\"degrees\":10})");

            var refused = await chat.AnswerAsync(ApprovalChoice.Rejected, ordered);
            Assert.That(eye.Camera.Orders, Is.Empty);
            Assert.That(refused.Read, Does.Contain("The person said no to this call, so it was not run."));
        });
    }

    /// <summary>
    /// Ten more to the left from -30 is past the head's reach. The Eye refuses it in its own words, though he said yes,
    /// and doesn't go to the nearest angle it could reach.
    /// </summary>
    [Test]
    public async Task PastTheLimit_TheHeadStaysWhereItIs()
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();
        await eye.Camera.FaceAsync(new AimAngles(-30, 0));

        await BenchChat.RunAsync(async chat =>
        {
            var ordered = await chat.CallAsync(EyeCall.Pan(-40));
            AssertAsked(ordered, "eye_camera_set_pan({\"degrees\":-40})");

            var refused = await chat.AnswerAsync(ApprovalChoice.Approved, ordered);
            const string refusal =
                "The camera can't turn its pan to -40 degrees, only -35 to 35. It did not move.";
            Assert.That(eye.Camera.Orders, Is.Empty);
            Assert.That(eye.Camera.Aim, Is.EqualTo(new AimAngles(-30, 0)));
            Assert.That(refused.Read, Does.Contain(Failed).And.Contain(refusal));
        });
    }

    /// <summary>While the Eye only watches it refuses a turn, though he said yes, and the model reads why.</summary>
    [Test]
    public async Task WhileWatching_ATurn_IsRefused_ThoughHeSaidYes()
    {
        await using var eye = await PretendEye.StartAsync();

        await BenchChat.RunAsync(async chat =>
        {
            var ordered = await chat.CallAsync(EyeCall.Pan(10));
            AssertAsked(ordered, "eye_camera_set_pan({\"degrees\":10})");

            var refused = await chat.AnswerAsync(ApprovalChoice.Approved, ordered);
            const string refusal =
                "camera_set_pan isn't allowed while the camera is in Watching, so nothing was asked.";
            Assert.That(eye.Camera.Orders, Is.Empty);
            Assert.That(refused.Read, Does.Contain(Failed).And.Contain(refusal));
        });
    }

    /// <summary>
    /// The head turns and its answer never comes. The order went out once, the model reads that nobody knows whether it
    /// ran, and when it makes the same call again he is asked again first.
    /// </summary>
    [Test]
    public async Task WhenTheAnswerIsLost_TheOrderIsNotSentAgain()
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();
        eye.Camera.KeepsTurnsUnanswered = true;

        await BenchChat.RunAsync(ShortWaits, async chat =>
        {
            var ordered = await chat.CallInTurnAsync(EyeCall.Pan(10), EyeCall.Pan(10));
            AssertAsked(ordered, "eye_camera_set_pan({\"degrees\":10})");

            var lost = await chat.AnswerAsync(ApprovalChoice.Approved, ordered);
            Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { new AimAngles(10, 0) }));
            Assert.That(eye.Camera.Aim, Is.EqualTo(new AimAngles(10, 0)));
            Assert.That(lost.Read, Does.Contain("may or may not have run"));
            AssertAsked(lost, "eye_camera_set_pan({\"degrees\":10})");
        });
    }

    /// <summary>
    /// "10 left" from 20 ends at 10, and once somebody has turned the head to -5 the same order ends at -15. A picture
    /// gives the angle to count from, and the angle ordered is where the head goes, never how far.
    /// </summary>
    [Test]
    public async Task TenLeft_IsCounted_FromWhereTheCameraFacesNow()
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();
        await eye.Camera.FaceAsync(new AimAngles(20, 0));

        await BenchChat.RunAsync(async chat =>
        {
            var first = await chat.CallInTurnAsync(EyeCall.Picture, EyeCall.Pan(10));
            Assert.That(first.Read, Does.Contain("facing pan 20 and tilt 0 degrees."));
            await chat.AnswerAsync(ApprovalChoice.Approved, first);
            Assert.That(eye.Camera.Aim, Is.EqualTo(new AimAngles(10, 0)));

            await eye.Camera.FaceAsync(new AimAngles(-5, 0));
            var second = await chat.CallInTurnAsync(EyeCall.Picture, EyeCall.Pan(-15));
            Assert.That(second.Read, Does.Contain("facing pan -5 and tilt 0 degrees."));
            await chat.AnswerAsync(ApprovalChoice.Approved, second);
            Assert.That(eye.Camera.Aim, Is.EqualTo(new AimAngles(-15, 0)));
        });
    }

    /// <summary>He was asked about this one call, whole, and about no other.</summary>
    private static void AssertAsked(CallOutcome outcome, string call) =>
        Assert.That(outcome.Asked.Select(asked => asked.Call), Is.EqualTo(new[] { call }), "What he was asked about");
}
