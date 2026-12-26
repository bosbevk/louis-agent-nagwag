using System.Buffers.Binary;
using System.Globalization;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;

namespace Nagwag.Packs.Watch.Speaking.Voices.Pretend;

/// <summary>
/// A voice with no provider behind it: a quiet tone that lasts as long as the words would take to say. A test can make
/// it slow, out, failing or longer, and read what it was asked.
/// </summary>
/// <remarks>
/// Fowler's fake: a working object that takes a shortcut, here a tone instead of speech. It keeps the real voices'
/// interface, so everything that asks for a voice runs with no key, no internet and no Piper.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0021-speech-is-made-on-the-main-computer.md">decision record 0021: speech is made on the main computer and sent as finished sound</seealso>
public sealed class PretendVoice(TimeProvider clock) : IVoiceProvider
{
    /// <summary>How long one letter takes: 160 letters last 12.8 seconds, as the slowest real voices take.</summary>
    public const int MillisecondsPerLetter = 80;

    /// <summary>How many of the sounds it was asked for it keeps, the latest ones.</summary>
    public const int MostKept = 100;

    /// <summary>How many waves the tone makes in a second, the A an orchestra tunes to.</summary>
    private const int WavesPerSecond = 440;

    /// <summary>The tone's highest sample, about a sixteenth of the loudest there is, so it is quiet.</summary>
    private const short HighestSample = 2_000;

    private readonly Lock _gate = new();
    private readonly List<AskedVoice> _asked = [];

    /// <summary>How long it takes to make a sound, or to fail at it. At first that is no time at all.</summary>
    public TimeSpan TakesToMake { get; set; }

    /// <summary>How long the next sounds last, or none for as long as their words take.</summary>
    public TimeSpan? SoundLasts { get; set; }

    /// <summary>Why it can't speak, known before it is asked for a sound, or none when it can.</summary>
    public VoiceFailure? Out { get; set; }

    /// <summary>What it throws instead of giving a sound, or none when it gives one.</summary>
    public VoiceFailedException? Failure { get; set; }

    /// <summary>
    /// The latest sounds it was asked for, at most <see cref="MostKept"/>, in order, as a copy, also the ones that
    /// failed or were called off.
    /// </summary>
    public IReadOnlyList<AskedVoice> Asked
    {
        get
        {
            lock (_gate)
                return [.. _asked];
        }
    }

    /// <inheritdoc />
    public VoiceFailure? FindWhyOut(VoiceProfile profile) => Out;

    /// <inheritdoc />
    public async Task<SpeechSound> MakeAsync(VoiceProfile profile, string words, CancellationToken cancellationToken)
    {
        // Kept before anything can end the call, so a caller that should have stopped asking is found out.
        var asked = new AskedVoice(profile, words);
        Keep(asked);

        await Task.Delay(TakesToMake, clock, cancellationToken);

        if (Failure is { } failure)
            throw failure;

        return ToneOf(SoundLasts ?? TimeToSay(words));
    }

    /// <summary>Adds one sound it was asked for to the list, and lets the oldest go when the list is full.</summary>
    private void Keep(AskedVoice asked)
    {
        lock (_gate)
        {
            if (_asked.Count == MostKept)
                _asked.RemoveAt(0);

            _asked.Add(asked);
        }
    }

    /// <summary>How long the words take to say. An accented letter counts once, however it is written.</summary>
    private static TimeSpan TimeToSay(string words) =>
        TimeSpan.FromMilliseconds(new StringInfo(words).LengthInTextElements * MillisecondsPerLetter);

    /// <summary>A quiet tone of this length. One that comes to no samples is a bad sound.</summary>
    private static SpeechSound ToneOf(TimeSpan length)
    {
        // The nearest whole sample: a time can't hold one sample exactly, so cutting off would lose the last one.
        var count = (int)Math.Round(length.TotalSeconds * SpeechSound.SampleRate);
        if (count < 1)
            throw new VoiceFailedException(VoiceFailure.BadSound);

        var samples = new byte[count * SpeechSound.BytesPerSample];
        for (var at = 0; at < count; at++)
        {
            var wave = Math.Sin(Math.Tau * WavesPerSecond * at / SpeechSound.SampleRate);
            var sample = (short)(HighestSample * wave);
            BinaryPrimitives.WriteInt16LittleEndian(samples.AsSpan(at * SpeechSound.BytesPerSample), sample);
        }

        return SpeechSound.FromSamples(samples);
    }

    /// <summary>One sound it was asked for: in which voice, and the words.</summary>
    public sealed record AskedVoice(VoiceProfile Profile, string Words);
}
