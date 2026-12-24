using LouisAgent.Core.Agent.Approvals;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.AlertEye;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

/// <summary>
/// The Eye a person starts to order by hand takes a picture, a turn and a sentence, for as long as he leaves it on.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class AlertRunTests
{
    /// <summary>One sample of the Eye's sensors.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(500);

    /// <summary>How long an Eye may take to keep up with one tick, or a run to do what is waited for.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>The alert has no end of its own: an hour with nobody there leaves it on.</summary>
    [Test]
    public async Task AnHourLater_WithNobodyThereAnyMore_TheAlertIsStillOn()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 24, 20, 0, 0, TimeSpan.Zero));
        await using var eye = await PretendEye.StartAsync(clock: clock);

        // The Eye reads its sensors by its clock, so it notices somebody only while the clock moves.
        var raising = new AlertRun(eye, TextWriter.Null).RaiseAsync();
        while (!raising.IsCompleted)
            await LetATickPassAsync(clock, eye);
        await raising;

        eye.Presence.Sense(new PresenceReading(new RadarReading(false, 0), new HeatReading(false)));
        var anHourLater = clock.GetUtcNow().AddHours(1);
        while (clock.GetUtcNow() < anHourLater)
            await LetATickPassAsync(clock, eye);

        Assert.That(eye.State, Is.EqualTo(OperatingState.Alert));
    }

    /// <summary>
    /// Asked over the real connection, with his yes, the Eye takes a picture, turns and speaks. Only an alert lets it
    /// do all three.
    /// </summary>
    [Test]
    public async Task APicture_ATurnAndASentence_AreAllTaken()
    {
        await using var eye = await PretendEye.StartAsync();
        await new AlertRun(eye, TextWriter.Null).RaiseAsync();

        await BenchChat.RunAsync(async chat =>
        {
            var picture = await chat.CallAsync(EyeCall.Picture);
            var turn = await chat.CallAsync(EyeCall.Pan(-27));
            await chat.AnswerAsync(ApprovalChoice.Approved, turn);
            var sentence = await chat.CallAsync(EyeCall.Speak("Good evening."));
            await chat.AnswerAsync(ApprovalChoice.Approved, sentence);

            Assert.Multiple(() =>
            {
                Assert.That(picture.Read, Does.Contain("pan -17"));
                Assert.That(eye.Camera.Taken, Has.Count.EqualTo(1));
                Assert.That(eye.Camera.Orders, Is.EqualTo(new[] { new AimAngles(-27, 0) }));
                Assert.That(eye.Speaker.Said.Select(said => said.Text), Is.EqualTo(new[] { "Good evening." }));
            });
        });
    }

    /// <summary>
    /// Each order is written as the head gets it, the last one before the end too. An Eye whose alert is over says so
    /// and stops, since it no longer takes everything.
    /// </summary>
    [Test]
    public async Task AnEyeThatLeavesItsAlert_SaysSo_AndStops()
    {
        await using var eye = await PretendEye.StartAsync();
        var screen = new StringWriter { NewLine = "\n" };
        var run = new AlertRun(eye, screen);
        await run.RaiseAsync();

        await eye.Camera.AimAtAsync(new AimAngles(-27, 0), CancellationToken.None);
        await eye.Camera.AimAtAsync(new AimAngles(-27, 5), CancellationToken.None);
        var holding = run.HoldAsync(CancellationToken.None);
        await eye.ClearAlertAsync();

        Assert.That(await holding.WaitAsync(Patience), Is.False);
        Assert.That(screen.ToString(), Is.EqualTo("""
            Ready, facing pan -17, tilt 0. It takes a picture, turns and speaks, until you press Ctrl+C here.
            Each order its head gets is written below.
            Order 1 to the head: pan -27, tilt 0.
            Order 2 to the head: pan -27, tilt 5.
            The pretend Eye left its alert by itself. It is in the state recovery now, where it no longer takes
            every order, so it stops. Orders its head got: 2.

            """));
    }

    /// <summary>Moves the Eye's clock by one sample, and waits until the Eye has read its sensors again.</summary>
    private static async Task LetATickPassAsync(FakeTimeProvider clock, PretendEye eye)
    {
        var before = eye.Presence.Reads;
        clock.Advance(Tick);

        using var patience = new CancellationTokenSource(Patience);
        while (eye.Presence.Reads == before)
        {
            patience.Token.ThrowIfCancellationRequested();
            await Task.Yield();
        }
    }
}
