using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Chat;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli;

/// <summary>
/// How far a person's yes reaches: over the one call he was asked about, never over the next one, another angle, or
/// half of what he was asked.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class BenchYesTests
{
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
    /// Even his yes for the rest of the chat holds for one angle alone: the same turn runs again unasked, and one
    /// degree further he is asked.
    /// </summary>
    [Test]
    public async Task AYesForTheWholeChat_CoversNoOtherAngle()
    {
        await using var eye = await PretendEye.StartAsync();
        await eye.NoticeSomeoneAsync();
        AimAngles[] ordered = [new(10, 0), new(10, 0)];

        await BenchChat.RunAsync(async chat =>
        {
            var first = await chat.CallAsync(EyeCall.Pan(10));
            Assert.That(first.Asked, Has.Count.EqualTo(1));
            await chat.AnswerAsync(ApprovalChoice.ApprovedForThisChat, first);

            var same = await chat.CallAsync(EyeCall.Pan(10));
            Assert.That(same.Asked, Is.Empty);
            Assert.That(eye.Camera.Orders, Is.EqualTo(ordered));

            var further = await chat.CallAsync(EyeCall.Pan(11));
            Assert.That(further.Asked, Has.Count.EqualTo(1));
            Assert.That(eye.Camera.Orders, Is.EqualTo(ordered));
        });
    }
}
