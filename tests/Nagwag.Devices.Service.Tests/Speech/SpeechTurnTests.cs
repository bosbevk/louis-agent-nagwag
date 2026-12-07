using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Service.Messages.Speech;
using Nagwag.Devices.Service.Messages.Speech.Holes;
using Nagwag.Devices.Service.Speech;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Speech;

/// <summary>
/// One utterance at a time: a second is refused while the first is spoken, and after it the speaker rests for five
/// seconds, counted from when it fell silent. Every turn here runs on a pretend clock, so no test waits.
/// </summary>
public class SpeechTurnTests
{
    private FakeTimeProvider _clock = null!;
    private CameraStates _states = null!;
    private SpeechTurn _turn = null!;

    /// <summary>
    /// A turn with the device's own limits, on a clock that moves only when a test moves it, under the camera's state.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider();
        _states = new CameraStates(_clock);
        _turn = new SpeechTurn(SpeechLimits.Default, _clock, _states);
    }

    /// <summary>The state's lease goes with it.</summary>
    [TearDown]
    public void TearDown() => _states.Dispose();

    /// <summary>A free speaker gives its turn.</summary>
    [Test]
    public void AFreeSpeaker_GivesItsTurn()
    {
        var taken = TakeNow(out var refusal);

        Assert.That(taken, Is.True);
        Assert.That(refusal, Is.Null);
    }

    /// <summary>A second turn while the first is held is refused, saying the speaker is speaking.</summary>
    [Test]
    public void ASecondTurn_WhileTheFirstIsHeld_IsRefused_SayingTheSpeakerIsSpeaking()
    {
        TakeNow(out _);

        var taken = TakeNow(out var refusal);

        Assert.That(taken, Is.False);
        Assert.That(refusal, Is.EqualTo(MessageText.Template(SpeechToolMessage.Speaking)));
    }

    /// <summary>
    /// Once freed, a turn is refused for five seconds, saying the whole seconds left rounded up, and at exactly five
    /// seconds it is given.
    /// </summary>
    [Test]
    public void AfterATurn_TheSpeakerRestsFiveSeconds_SayingTheSecondsLeft()
    {
        TakeNow(out _);
        _turn.Free();

        var atOnce = TakeNow(out var fiveLeft);
        _clock.Advance(TimeSpan.FromSeconds(4.5));
        var halfASecondBefore = TakeNow(out var oneLeft);
        _clock.Advance(TimeSpan.FromSeconds(0.5));
        var atFive = TakeNow(out var none);

        Assert.That(atOnce, Is.False);
        Assert.That(fiveLeft, Is.EqualTo(CoolingDown(5)));
        Assert.That(halfASecondBefore, Is.False);
        Assert.That(oneLeft, Is.EqualTo(CoolingDown(1)));
        Assert.That(atFive, Is.True);
        Assert.That(none, Is.Null);
    }

    /// <summary>
    /// The rest starts when the speaker falls silent, not when it began: a long utterance still rests five seconds.
    /// </summary>
    [Test]
    public void TheRest_StartsWhenTheTurnIsFreed_NotWhenItWasTaken()
    {
        TakeNow(out _);
        _clock.Advance(TimeSpan.FromSeconds(12));
        _turn.Free();

        var atOnce = TakeNow(out var fiveLeft);
        _clock.Advance(TimeSpan.FromSeconds(5));
        var atFive = TakeNow(out _);

        Assert.That(atOnce, Is.False);
        Assert.That(fiveLeft, Is.EqualTo(CoolingDown(5)));
        Assert.That(atFive, Is.True);
    }

    /// <summary>Of many asking at once for a free speaker, exactly one is given the turn.</summary>
    [Test]
    public async Task ManyAskingAtOnce_ExactlyOneIsGivenTheTurn()
    {
        using var start = new ManualResetEventSlim();
        var asking = Enumerable.Range(0, 50)
            .Select(_ => Task.Run(() =>
            {
                start.Wait();
                return TakeNow(out var _);
            }))
            .ToList();

        start.Set();
        var answers = await Task.WhenAll(asking);

        Assert.That(answers.Count(taken => taken), Is.EqualTo(1));
    }

    /// <summary>
    /// A ticket of the state now takes the speaker, and the token handed back stops when the call is cancelled or the
    /// state ends.
    /// </summary>
    [Test]
    public void ATicketOfTheStateNow_TakesTheSpeaker_WithTheCallJoinedToTheLease()
    {
        using var call = new CancellationTokenSource();

        var taken = _turn.TryTake(_states.Ticket, call.Token, out var joined, out var refusal);
        using (joined)
        {
            Assert.That(taken, Is.True);
            Assert.That(refusal, Is.Null);
            Assert.That(joined!.IsCancellationRequested, Is.False);

            _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);

            Assert.That(joined.IsCancellationRequested, Is.True);
        }
    }

    /// <summary>The call's own cancellation reaches the token handed back.</summary>
    [Test]
    public void ACancelledCall_CancelsTheTokenHandedBack()
    {
        using var call = new CancellationTokenSource();
        _turn.TryTake(_states.Ticket, call.Token, out var joined, out _);
        Assert.That(joined, Is.Not.Null);
        using (joined)
        {
            call.Cancel();

            Assert.That(joined!.IsCancellationRequested, Is.True);
        }
    }

    /// <summary>
    /// A ticket from before the state changed is refused, saying so, and the speaker is neither taken nor set resting.
    /// </summary>
    [Test]
    public void ATicketFromAnEarlierState_IsRefused_AndTheSpeakerStaysFree()
    {
        var stale = _states.Ticket;
        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);

        var taken = _turn.TryTake(stale, CancellationToken.None, out var joined, out var refusal);
        var next = _turn.TryTake(_states.Ticket, CancellationToken.None, out var nextJoined, out _);
        nextJoined?.Dispose();

        Assert.That(taken, Is.False);
        Assert.That(joined, Is.Null);
        Assert.That(refusal, Is.EqualTo(MessageText.Template(SpeechToolMessage.StateChanged)));
        Assert.That(next, Is.True);
    }

    /// <summary>A ticket from before the state changed is refused as such even while the speaker is speaking.</summary>
    [Test]
    public void ATicketFromAnEarlierState_WhileSpeaking_IsRefusedAsStale()
    {
        var stale = _states.Ticket;
        TakeNow(out _);
        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);

        _turn.TryTake(stale, CancellationToken.None, out _, out var refusal);

        Assert.That(refusal, Is.EqualTo(MessageText.Template(SpeechToolMessage.StateChanged)));
    }

    /// <summary>A ticket of the state now, while the speaker is speaking, is refused saying it is speaking.</summary>
    [Test]
    public void ATicketOfTheStateNow_WhileSpeaking_IsRefusedAsSpeaking()
    {
        TakeNow(out _);

        var taken = _turn.TryTake(_states.Ticket, CancellationToken.None, out var joined, out var refusal);

        Assert.That(taken, Is.False);
        Assert.That(joined, Is.Null);
        Assert.That(refusal, Is.EqualTo(MessageText.Template(SpeechToolMessage.Speaking)));
    }

    /// <summary>Of many asking at once with a ticket of the state now, exactly one is given the turn.</summary>
    [Test]
    public async Task ManyAskingAtOnceWithATicket_ExactlyOneIsGivenTheTurn()
    {
        var ticket = _states.Ticket;
        using var start = new ManualResetEventSlim();
        var asking = Enumerable.Range(0, 50)
            .Select(asker => Task.Run(() =>
            {
                start.Wait();
                var taken = _turn.TryTake(ticket, CancellationToken.None, out var joined, out _);
                joined?.Dispose();
                return taken;
            }))
            .ToList();

        start.Set();
        var answers = await Task.WhenAll(asking);

        Assert.That(answers.Count(taken => taken), Is.EqualTo(1));
    }

    /// <summary>An utterance's take of the speaker under the ticket of the state now, or why not.</summary>
    private bool TakeNow(out string? refusal)
    {
        var taken = _turn.TryTake(_states.Ticket, CancellationToken.None, out var joined, out refusal);
        joined?.Dispose();
        return taken;
    }

    /// <summary>The refusal that says how many whole seconds of rest are left.</summary>
    private static string CoolingDown(int secondsLeft)
    {
        var left = new CoolingDownHoles(secondsLeft);
        return MessageText.Format(SpeechToolMessage.CoolingDown, left);
    }
}
