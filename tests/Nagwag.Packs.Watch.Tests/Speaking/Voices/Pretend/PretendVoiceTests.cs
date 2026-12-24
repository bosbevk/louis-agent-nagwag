using System.Runtime.InteropServices;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Speaking;
using Nagwag.Packs.Watch.Speaking.Voices;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;
using Nagwag.Packs.Watch.Speaking.Voices.Pretend;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;

namespace Nagwag.Packs.Watch.Tests.Speaking.Voices.Pretend;

/// <summary>
/// The pretend voice behaves as a real one would: a sound as long as its words, slow, failing or called off when a
/// test says so, and it keeps what it was asked.
/// </summary>
public class PretendVoiceTests
{
    /// <summary>How long a call that should end may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>How long a call that should go on is watched, in real time.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    /// <summary>The English voice the tests ask for.</summary>
    private static readonly VoiceProfile Leah = new(
        "leah", VoiceProviderName.Azure, "en-ZA-LeahNeural", SpokenLanguage.English, Speaker: null, StandIn: null);

    /// <summary>The Afrikaans voice the tests ask for.</summary>
    private static readonly VoiceProfile Willem = new(
        "willem", VoiceProviderName.Azure, "af-ZA-WillemNeural", SpokenLanguage.Afrikaans, Speaker: null,
        StandIn: null);

    /// <summary>
    /// The sound lasts 80 ms for each letter, and an accented letter written as two characters is still one letter.
    /// </summary>
    [TestCase("good evening", 960)]
    [TestCase("Mo\u0302re", 320)]
    public async Task TheSound_LastsAsLongAsItsWords(string words, int milliseconds)
    {
        var voice = new PretendVoice(new FakeTimeProvider());

        var sound = await voice.MakeAsync(Leah, words, CancellationToken.None).WaitAsync(Patience);

        Assert.That(sound.Duration, Is.EqualTo(TimeSpan.FromMilliseconds(milliseconds)));
    }

    /// <summary>
    /// A test can ask for a sound of its own length, down to one sample more than 15 seconds, and hears a quiet tone
    /// of 440 Hz.
    /// </summary>
    [Test]
    public async Task ALengthOfTheTestsOwn_IsKeptToTheSample_AsAQuietTone()
    {
        // One sample is 453 ticks and a half, and a sound says its length in whole ticks.
        var lasts = TimeSpan.FromSeconds(15) + TimeSpan.FromTicks(453);
        var voice = new PretendVoice(new FakeTimeProvider()) { SoundLasts = lasts };

        var sound = await voice.MakeAsync(Leah, "good evening", CancellationToken.None).WaitAsync(Patience);

        var samples = SamplesOf(sound);
        Assert.Multiple(() =>
        {
            Assert.That(sound.Duration, Is.EqualTo(lasts));
            Assert.That(RisesOf(samples), Is.EqualTo(440 * 15).Within(1), "the tone isn't 440 Hz");
            Assert.That(samples.Max(), Is.InRange(500, 4_096), "the tone isn't there, or isn't quiet");
        });
    }

    /// <summary>A slow voice isn't done at 1,999 ms and is at 2,000, whether it gives a sound or fails.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task ASlowVoice_TakesItsTime_AlsoToFail(bool fails)
    {
        var clock = new FakeTimeProvider();
        var voice = new PretendVoice(clock)
        {
            TakesToMake = TimeSpan.FromSeconds(2),
            Failure = fails ? new VoiceFailedException(VoiceFailure.BrokenOff) : null
        };

        var making = voice.MakeAsync(Leah, "good evening", CancellationToken.None);
        clock.Advance(TimeSpan.FromMilliseconds(1_999));

        // A voice that didn't wait its whole time would have ended here.
        Assert.That(await IsOverWithinAsync(making, Moment), Is.False, "the voice is done too soon");

        clock.Advance(TimeSpan.FromMilliseconds(1));

        Assert.That(await IsOverWithinAsync(making, Patience), Is.True, "the voice is never done");
    }

    /// <summary>A failing voice gives no sound, and says why, with the status its service answered.</summary>
    [Test]
    public void AFailingVoice_SaysWhy_AndGivesNoSound()
    {
        var voice = new PretendVoice(new FakeTimeProvider())
        {
            Failure = new VoiceFailedException(VoiceFailure.Refused, statusCode: 401)
        };

        var making = voice.MakeAsync(Leah, "good evening", CancellationToken.None);

        Assert.That(async () => await making.WaitAsync(Patience), Throws.TypeOf<VoiceFailedException>()
            .With.Property(nameof(VoiceFailedException.Why)).EqualTo(VoiceFailure.Refused)
            .And.Property(nameof(VoiceFailedException.StatusCode)).EqualTo(401));
    }

    /// <summary>
    /// A sound that comes to nothing, from no words or from a length of less than half a sample, is a bad sound: said
    /// once its time has passed, and kept as asked.
    /// </summary>
    [TestCase("", null)]
    [TestCase("good evening", 200)]
    public async Task ASoundOfNoSamples_IsABadSound(string words, int? ticks)
    {
        var clock = new FakeTimeProvider();
        var voice = new PretendVoice(clock)
        {
            TakesToMake = TimeSpan.FromSeconds(2),
            SoundLasts = ticks is { } length ? TimeSpan.FromTicks(length) : null
        };

        var making = voice.MakeAsync(Leah, words, CancellationToken.None);
        clock.Advance(TimeSpan.FromMilliseconds(1_999));
        var isOverTooSoon = await IsOverWithinAsync(making, Moment);
        clock.Advance(TimeSpan.FromMilliseconds(1));

        var asked = new PretendVoice.AskedVoice(Leah, words);
        Assert.Multiple(() =>
        {
            Assert.That(isOverTooSoon, Is.False, "the voice is done too soon");
            Assert.That(async () => await making.WaitAsync(Patience), Throws.TypeOf<VoiceFailedException>()
                .With.Property(nameof(VoiceFailedException.Why)).EqualTo(VoiceFailure.BadSound));
            Assert.That(voice.Asked, Is.EqualTo(new[] { asked }));
        });
    }

    /// <summary>A voice called off halfway ends right then, with the clock standing still.</summary>
    [Test]
    public async Task AVoiceCalledOffHalfway_EndsAtOnce()
    {
        var clock = new FakeTimeProvider();
        var voice = new PretendVoice(clock) { TakesToMake = TimeSpan.FromSeconds(2) };
        using var calledOff = new CancellationTokenSource();

        var making = voice.MakeAsync(Leah, "good evening", calledOff.Token);
        clock.Advance(TimeSpan.FromSeconds(1));
        await calledOff.CancelAsync();

        Assert.That(async () => await making.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>
    /// It keeps every sound it was asked for, in order, also one called off before it began, so a caller that should
    /// have stopped asking is found out. A list already read doesn't change.
    /// </summary>
    [Test]
    public async Task WhatItWasAsked_IsKeptInOrder_AlsoWhenCalledOff()
    {
        var voice = new PretendVoice(new FakeTimeProvider());
        await voice.MakeAsync(Leah, "good evening", CancellationToken.None).WaitAsync(Patience);
        var atFirst = voice.Asked;

        var making = voice.MakeAsync(Willem, "goeienaand", new CancellationToken(canceled: true));

        var first = new PretendVoice.AskedVoice(Leah, "good evening");
        var second = new PretendVoice.AskedVoice(Willem, "goeienaand");
        Assert.Multiple(() =>
        {
            Assert.That(async () => await making.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
            Assert.That(voice.Asked, Is.EqualTo(new[] { first, second }));
            Assert.That(atFirst, Is.EqualTo(new[] { first }));
        });
    }

    /// <summary>Asked for more than 100 sounds it keeps the latest 100, so it never fills the memory.</summary>
    [Test]
    public async Task AskedOver100Times_ItKeepsTheLatest100()
    {
        var voice = new PretendVoice(new FakeTimeProvider());
        foreach (var number in Enumerable.Range(1, 101))
            await voice.MakeAsync(Leah, $"{number}", CancellationToken.None).WaitAsync(Patience);

        var kept = voice.Asked.Select(asked => asked.Words);

        Assert.That(kept, Is.EqualTo(Enumerable.Range(2, 100).Select(number => $"{number}")));
    }

    /// <summary>A voice is there until a test says it is out, and saying why isn't being asked for a sound.</summary>
    [Test]
    public void AVoiceThatIsOut_SaysWhy_WithoutBeingAsked()
    {
        var voice = new PretendVoice(new FakeTimeProvider());
        var atFirst = voice.FindWhyOut(Leah);

        voice.Out = VoiceFailure.NoKey;

        Assert.Multiple(() =>
        {
            Assert.That(atFirst, Is.Null);
            Assert.That(voice.FindWhyOut(Leah), Is.EqualTo(VoiceFailure.NoKey));
            Assert.That(voice.Asked, Is.Empty);
        });
    }

    /// <summary>Whether the call is over within this much real time, however it ended.</summary>
    private static async Task<bool> IsOverWithinAsync(Task call, TimeSpan wait)
    {
        await Task.WhenAny(call, Task.Delay(wait)).ConfigureAwait(false);
        return call.IsCompleted;
    }

    /// <summary>The sound's samples, without the header in front of them.</summary>
    private static short[] SamplesOf(SpeechSound sound) =>
        MemoryMarshal.Cast<byte, short>(sound.Wav.Span[SpeechSound.HeaderBytes..]).ToArray();

    /// <summary>How often the samples rise from below zero, which a tone does once in each of its waves.</summary>
    private static int RisesOf(short[] samples) =>
        samples.Zip(samples.Skip(1)).Count(pair => pair is { First: < 0, Second: >= 0 });
}
