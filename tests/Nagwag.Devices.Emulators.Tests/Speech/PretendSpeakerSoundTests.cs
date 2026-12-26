using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Emulators.Speech;

namespace Nagwag.Devices.Emulators.Tests.Speech;

/// <summary>
/// The pretend speaker plays a sound for as long as it lasts, and whoever asked hears back only once it is silent,
/// also when the sound was cut off.
/// </summary>
public class PretendSpeakerSoundTests
{
    /// <summary>How long a call that should end may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>How long a call that should go on is watched, in real time.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    /// <summary>A sound of two seconds, 88,200 bytes of silence.</summary>
    private static readonly SpeechSound TwoSeconds = SpeechSound.FromSamples(new byte[88_200]);

    /// <summary>
    /// A sound cut off while the speaker still needs a moment to fall silent: the caller hears back only after that,
    /// when nothing plays any more, and the sound is kept as not whole.
    /// </summary>
    [Test]
    public async Task ACutOffSound_IsSilent_BeforeTheCallReturns()
    {
        var speaker = new PretendSpeaker { Clock = new FakeTimeProvider() };
        var held = speaker.Hold();
        using var cutOff = new CancellationTokenSource();

        var playing = speaker.PlayAsync(TwoSeconds, 60, cutOff.Token);
        await cutOff.CancelAsync();

        // A speaker that let the cut-off end the call before it was silent would have ended it here.
        Assert.That(await IsOverWithinAMomentAsync(playing), Is.False, "the call is over before the speaker is silent");
        Assert.Multiple(() =>
        {
            Assert.That(held.Reached.IsCompleted, Is.True);
            Assert.That(speaker.IsPlaying, Is.True);
        });

        held.Release();

        Assert.That(async () => await playing.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.Multiple(() =>
        {
            Assert.That(speaker.IsPlaying, Is.False);
            Assert.That(speaker.Played, Is.EqualTo(new[] { new PlayedSound(TwoSeconds, 60, WasWhole: false) }));
        });
    }

    /// <summary>
    /// A sound cut off halfway ends right then, with the clock standing still, and is kept as not whole.
    /// </summary>
    [Test]
    public async Task ASoundCutOffHalfway_EndsAtOnce_AndIsKeptAsNotWhole()
    {
        var clock = new FakeTimeProvider();
        var speaker = new PretendSpeaker { Clock = clock };
        using var cutOff = new CancellationTokenSource();

        var playing = speaker.PlayAsync(TwoSeconds, 60, cutOff.Token);
        clock.Advance(TimeSpan.FromSeconds(1));
        await cutOff.CancelAsync();

        Assert.That(async () => await playing.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.Multiple(() =>
        {
            Assert.That(speaker.IsPlaying, Is.False);
            Assert.That(speaker.Played, Is.EqualTo(new[] { new PlayedSound(TwoSeconds, 60, WasWhole: false) }));
        });
    }

    /// <summary>A two second sound still plays at 1,999 ms, and at 2,000 it is over and kept whole.</summary>
    [Test]
    public async Task ASound_TakesAsLongAsItLasts_AndIsKeptWithItsVolume()
    {
        var clock = new FakeTimeProvider();
        var speaker = new PretendSpeaker { Clock = clock };

        var playing = speaker.PlayAsync(TwoSeconds, 70, CancellationToken.None);
        clock.Advance(TimeSpan.FromMilliseconds(1_999));

        // A sound that ran short would have ended here.
        Assert.That(await IsOverWithinAMomentAsync(playing), Is.False, "the sound is over too soon");
        Assert.Multiple(() =>
        {
            Assert.That(speaker.IsPlaying, Is.True);
            Assert.That(speaker.Played, Is.Empty);
        });

        clock.Advance(TimeSpan.FromMilliseconds(1));

        Assert.That(async () => await playing.WaitAsync(Patience), Throws.Nothing);
        Assert.Multiple(() =>
        {
            Assert.That(speaker.IsPlaying, Is.False);
            Assert.That(speaker.Played, Is.EqualTo(new[] { new PlayedSound(TwoSeconds, 70, WasWhole: true) }));
        });
    }

    /// <summary>A sound whose caller has already given up isn't played, and isn't kept.</summary>
    [Test]
    public void ASoundAlreadyCancelled_Throws_AndIsNotKept()
    {
        var speaker = new PretendSpeaker { Clock = new FakeTimeProvider() };

        var playing = speaker.PlayAsync(TwoSeconds, 60, new CancellationToken(canceled: true));

        Assert.That(async () => await playing.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(speaker.Played, Is.Empty);
    }

    /// <summary>A volume is a percentage: one below 0 or above 100 is refused, and the sound isn't kept.</summary>
    [TestCase(-1)]
    [TestCase(101)]
    public void AVolumeThatIsNoPercentage_IsRefused_AndNothingIsKept(int volumePercent)
    {
        var speaker = new PretendSpeaker { Clock = new FakeTimeProvider() };
        using var cutOff = new CancellationTokenSource();

        // A sound that was let through is cut off, so the call ends whatever the speaker did.
        var playing = speaker.PlayAsync(TwoSeconds, volumePercent, cutOff.Token);
        var isPlaying = speaker.IsPlaying;
        cutOff.Cancel();

        Assert.That(async () => await playing.WaitAsync(Patience), Throws.InstanceOf<ArgumentOutOfRangeException>()
            .With.Property(nameof(ArgumentException.ParamName)).EqualTo("volumePercent"));
        Assert.Multiple(() =>
        {
            Assert.That(isPlaying, Is.False);
            Assert.That(speaker.Played, Is.Empty);
        });
    }

    /// <summary>The softest and the loudest volume there are both play, and are kept as they were asked.</summary>
    [TestCase(0)]
    [TestCase(100)]
    public void TheSoftestAndTheLoudestVolume_BothPlay(int volumePercent)
    {
        var clock = new FakeTimeProvider();
        var speaker = new PretendSpeaker { Clock = clock };

        var playing = speaker.PlayAsync(TwoSeconds, volumePercent, CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(2));

        Assert.That(async () => await playing.WaitAsync(Patience), Throws.Nothing);
        Assert.That(speaker.Played, Is.EqualTo(new[] { new PlayedSound(TwoSeconds, volumePercent, WasWhole: true) }));
    }

    /// <summary>
    /// A caller that has already given up hears that, also when its volume is wrong, so a stop never looks like a
    /// mistake.
    /// </summary>
    [Test]
    public void ACallAlreadyCancelled_IsCancelled_WhateverItsVolume()
    {
        var speaker = new PretendSpeaker { Clock = new FakeTimeProvider() };

        var playing = speaker.PlayAsync(TwoSeconds, 101, new CancellationToken(canceled: true));

        Assert.That(async () => await playing.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>
    /// With the speaker failed, a sound fails as a real driver's would, naming the speaker and why, and isn't kept.
    /// </summary>
    [Test]
    public void WithTheSpeakerFailed_ASoundFailsNamingIt_AndIsNotKept()
    {
        var speaker = new PretendSpeaker { Clock = new FakeTimeProvider() };
        speaker.Answer(new PartHealth(DevicePart.Speaker, PartCondition.Unavailable, PartReason.Overheated));

        var playing = speaker.PlayAsync(TwoSeconds, 60, CancellationToken.None);
        var failure = Assert.ThrowsAsync<PartFailedException>(() => playing.WaitAsync(Patience));

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Part, Is.EqualTo(DevicePart.Speaker));
            Assert.That(failure?.Reason, Is.EqualTo(PartReason.Overheated));
            Assert.That(speaker.Played, Is.Empty);
        });
    }

    /// <summary>
    /// A second sound while one plays is refused and isn't kept, and the first goes on and still ends whole.
    /// </summary>
    [Test]
    public void ASecondSoundWhileOnePlays_IsRefused_AndTheFirstEndsWhole()
    {
        var speaker = new PretendSpeaker { Clock = new FakeTimeProvider() };
        var held = speaker.Hold();

        var first = speaker.PlayAsync(TwoSeconds, 60, CancellationToken.None);
        var second = speaker.PlayAsync(TwoSeconds, 80, CancellationToken.None);

        Assert.That(async () => await second.WaitAsync(Patience), Throws.InstanceOf<InvalidOperationException>());
        Assert.That(speaker.IsPlaying, Is.True);

        held.Release();

        Assert.That(async () => await first.WaitAsync(Patience), Throws.Nothing);
        Assert.Multiple(() =>
        {
            Assert.That(speaker.IsPlaying, Is.False);
            Assert.That(speaker.Played, Is.EqualTo(new[] { new PlayedSound(TwoSeconds, 60, WasWhole: true) }));
        });
    }

    /// <summary>Whether the call is over, after a short real wait that gives a wrong one the time to end.</summary>
    private static async Task<bool> IsOverWithinAMomentAsync(Task call)
    {
        await Task.WhenAny(call, Task.Delay(Moment)).ConfigureAwait(false);
        return call.IsCompleted;
    }
}
