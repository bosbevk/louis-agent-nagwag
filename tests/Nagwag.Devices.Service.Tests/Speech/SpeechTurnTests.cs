using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Service.Messages.Speech;
using Nagwag.Devices.Service.Messages.Speech.Holes;
using Nagwag.Devices.Service.Speech;

namespace Nagwag.Devices.Service.Tests.Speech;

/// <summary>
/// One utterance at a time: a second is refused while the first is spoken, and after it the speaker rests for five
/// seconds, counted from when it fell silent. Every turn here runs on a pretend clock, so no test waits.
/// </summary>
public class SpeechTurnTests
{
    private FakeTimeProvider _clock = null!;
    private SpeechTurn _turn = null!;

    /// <summary>A turn with the device's own limits, on a clock that moves only when a test moves it.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider();
        _turn = new SpeechTurn(SpeechLimits.Default, _clock);
    }

    /// <summary>A free speaker gives its turn.</summary>
    [Test]
    public void AFreeSpeaker_GivesItsTurn()
    {
        var taken = _turn.TryTake(out var refusal);

        Assert.That(taken, Is.True);
        Assert.That(refusal, Is.Null);
    }

    /// <summary>A second turn while the first is held is refused, saying the speaker is speaking.</summary>
    [Test]
    public void ASecondTurn_WhileTheFirstIsHeld_IsRefused_SayingTheSpeakerIsSpeaking()
    {
        _turn.TryTake(out _);

        var taken = _turn.TryTake(out var refusal);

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
        _turn.TryTake(out _);
        _turn.Free();

        var atOnce = _turn.TryTake(out var fiveLeft);
        _clock.Advance(TimeSpan.FromSeconds(4.5));
        var halfASecondBefore = _turn.TryTake(out var oneLeft);
        _clock.Advance(TimeSpan.FromSeconds(0.5));
        var atFive = _turn.TryTake(out var none);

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
        _turn.TryTake(out _);
        _clock.Advance(TimeSpan.FromSeconds(12));
        _turn.Free();

        var atOnce = _turn.TryTake(out var fiveLeft);
        _clock.Advance(TimeSpan.FromSeconds(5));
        var atFive = _turn.TryTake(out _);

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
                return _turn.TryTake(out var _);
            }))
            .ToList();

        start.Set();
        var answers = await Task.WhenAll(asking);

        Assert.That(answers.Count(taken => taken), Is.EqualTo(1));
    }

    /// <summary>The refusal that says how many whole seconds of rest are left.</summary>
    private static string CoolingDown(int secondsLeft)
    {
        var left = new CoolingDownHoles(secondsLeft);
        return MessageText.Format(SpeechToolMessage.CoolingDown, left);
    }
}
