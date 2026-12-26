using System.Globalization;
using LouisAgent.Abstractions.Logging;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Messages.VoiceLog;
using Nagwag.Packs.Watch.Messages.VoiceLog.Holes;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;

namespace Nagwag.Packs.Watch.Speaking.Voices;

/// <summary>
/// Makes a sentence in the voice a person chose for its language, and in that voice's stand-in when it can't speak.
/// Each voice is asked at most once for a sentence, and the next sentence starts with the chosen one again.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0021-speech-is-made-on-the-main-computer.md">decision record 0021: speech is made on the main computer and sent as finished sound</seealso>
public sealed class StandInVoice(
    ChosenVoices voices,
    IReadOnlyDictionary<VoiceProviderName, IVoiceProvider> providers,
    VoiceLimits limits,
    TimeProvider clock,
    ILogger<StandInVoice> logger)
{
    /// <summary>
    /// The sentence as sound with who spoke it, or no sound, and why each voice that failed did. A caller who calls it
    /// off gets an <see cref="OperationCanceledException"/>, and no other voice is asked.
    /// </summary>
    public async Task<MadeSpeech> MakeAsync(string words, SpokenLanguage language, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        List<FailedVoice> failed = [];
        for (var profile = voices.Of(language); profile is not null; profile = profile.StandIn)
        {
            try
            {
                var sound = await AskAsync(profile, words, cancellationToken);
                return new MadeSpeech(sound, profile, failed);
            }
            catch (VoiceFailedException failure)
            {
                // Called off while a voice was busy: that is no failure of the voice, and no reason to ask another.
                cancellationToken.ThrowIfCancellationRequested();

                var voice = new FailedVoice(profile, failure.Why, failure.StatusCode);
                failed.Add(voice);
                LogFailed(voice);

                // Nothing is broken when a sentence is too long, and another voice would need as long for it.
                if (voice.Why is VoiceFailure.TooLong) break;
            }
        }

        return new MadeSpeech(Sound: null, SpokenBy: null, failed);
    }

    /// <summary>Asks one voice for the sentence, within its time. What keeps it from speaking is a failure.</summary>
    private async Task<SpeechSound> AskAsync(VoiceProfile profile, string words, CancellationToken cancellationToken)
    {
        var provider = providers[profile.Provider];
        if (provider.FindWhyOut(profile) is { } whyOut) throw new VoiceFailedException(whyOut);

        var started = clock.GetTimestamp();
        using var bound = new CancellationTokenSource(limits.For(profile.Provider), clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, bound.Token);
        try
        {
            var sound = await provider.MakeAsync(profile, words, either.Token);
            if (sound.Duration > limits.LongestSound) throw new VoiceFailedException(VoiceFailure.TooLong);

            LogMade(profile, words, sound, clock.GetElapsedTime(started));
            return sound;
        }
        catch (OperationCanceledException)
        {
            // Its time ran out, or the caller called it off, which MakeAsync looks at before it counts any failure.
            throw new VoiceFailedException(VoiceFailure.TimedOut);
        }
    }

    /// <summary>Notes who made the sentence and how long it took, never the words.</summary>
    private void LogMade(VoiceProfile profile, string words, SpeechSound sound, TimeSpan took)
    {
        // An accented letter counts once, however it is written.
        var characters = new StringInfo(words).LengthInTextElements;
        var made = new MadeHoles(profile.Name, characters, (long)sound.Duration.TotalMilliseconds,
            (long)took.TotalMilliseconds);
        logger.Log(LogLevel.Information, VoiceLogMessage.Made, made);
    }

    /// <summary>Notes who made no sound, and why.</summary>
    private void LogFailed(FailedVoice voice)
    {
        var why = voice.Why.Wire();
        if (voice.StatusCode is not { } status)
        {
            var failed = new FailedHoles(voice.Profile.Name, why);
            logger.Log(LogLevel.Warning, VoiceLogMessage.Failed, failed);
            return;
        }

        var refused = new FailedWithStatusHoles(voice.Profile.Name, why, status);
        logger.Log(LogLevel.Warning, VoiceLogMessage.FailedWithStatus, refused);
    }
}
