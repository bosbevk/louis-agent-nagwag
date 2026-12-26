using System.Globalization;
using System.Text;
using LouisAgent.Abstractions.Logging;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Packs.Watch.Messages.VoiceLog;
using Nagwag.Packs.Watch.Speaking.Voices.Failures;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles;
using Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

namespace Nagwag.Packs.Watch.Speaking.Voices.Piper;

/// <summary>
/// Piper's voice: it starts one Piper for a sentence, gives it the words and takes the sound, one sentence at a time.
/// No Piper is left running after a sentence, and while one won't go, no other is started.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0021-speech-is-made-on-the-main-computer.md">decision record 0021: speech is made on the main computer and sent as finished sound</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md">the framework's ADR 0004: arguments as data</seealso>
public sealed class PiperVoice : IVoiceProvider, IDisposable
{
    private readonly PiperVoiceOptions _options;
    private readonly VoiceLimits _limits;
    private readonly ILogger<PiperVoice> _logger;
    private readonly Func<IReadOnlyList<string>, IPiperChild> _start;
    private readonly PiperReaper _reaper;

    // Never disposed: a sentence still being made has to give its turn back, and nobody asks for its wait handle.
    private readonly SemaphoreSlim _turn = new(1, 1);
    private volatile bool _isLetGo;

    /// <summary>
    /// The voice over the Piper in these settings. A program or a folder that isn't on this computer makes no voice.
    /// </summary>
    public PiperVoice(PiperVoiceOptions options, VoiceLimits limits, TimeProvider clock, ILogger<PiperVoice> logger)
        : this(options, limits, clock, logger, StarterFor(options))
    {
    }

    /// <summary>The voice over whatever this starts for each sentence, when it is given Piper's arguments.</summary>
    internal PiperVoice(PiperVoiceOptions options, VoiceLimits limits, TimeProvider clock, ILogger<PiperVoice> logger,
        Func<IReadOnlyList<string>, IPiperChild> start)
    {
        _options = options;
        _limits = limits;
        _logger = logger;
        _start = start;
        _reaper = new PiperReaper(limits.ReapBound, clock);
    }

    /// <summary>The variables of ours that Piper gets, by name. No other reaches it, so no key does.</summary>
    internal static IReadOnlyList<string> PassedOn { get; } =
    [
        // Windows' own folder and drive, and the folder for temporary files. A folder named after the drive's
        // variable, with Windows' cache files in it, appeared where Piper was started without the drive.
        "SystemRoot", "SystemDrive", "TEMP"
    ];

    /// <inheritdoc />
    public VoiceFailure? FindWhyOut(VoiceProfile profile)
    {
        if (_reaper.HoldsAChild) return VoiceFailure.StillRunning;
        if (!File.Exists(_options.Program)) return VoiceFailure.NotInstalled;

        // Looked at for every sentence, since a person can put another voice there while we run.
        return PiperModelFiles.Find(_options, profile.Voice) switch
        {
            null => VoiceFailure.NotInstalled,
            { IsAtOurRate: false } => VoiceFailure.BadSound,
            _ => null
        };
    }

    /// <inheritdoc />
    public async Task<SpeechSound> MakeAsync(VoiceProfile profile, string words, CancellationToken cancellationToken)
    {
        // Outside the try: one called off while it waits never had the turn, so it may not give one back.
        await _turn.WaitAsync(cancellationToken);
        try
        {
            // Looked at only now, since both can change while a sentence waits.
            ObjectDisposedException.ThrowIf(_isLetGo, this);
            if (FindWhyOut(profile) is { } why) throw new VoiceFailedException(why);

            return await SayAsync(profile, words, cancellationToken);
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>
    /// Lets go of a Piper that couldn't be ended, and refuses every sentence after it or still waiting its turn. A
    /// sentence being made isn't ended, so it is called off first.
    /// </summary>
    public void Dispose()
    {
        _isLetGo = true;
        _reaper.Dispose();
    }

    /// <summary>What starts a real Piper with these settings. A path that isn't on this computer is refused.</summary>
    private static Func<IReadOnlyList<string>, IPiperChild> StarterFor(PiperVoiceOptions options)
    {
        // The start's own check names what is wrong. This one only stops what skipped it, and repeats nothing.
        if (PiperVoiceOptions.IsPathRefused(options.Program) || PiperVoiceOptions.IsPathRefused(options.VoicesFolder))
            throw new ArgumentException(null, nameof(options));

        return arguments => new ProcessPiperChild(options.Program, arguments, PassedOn);
    }

    /// <summary>One sentence and its Piper, from its start until it has gone.</summary>
    private async Task<SpeechSound> SayAsync(VoiceProfile profile, string words, CancellationToken cancellationToken)
    {
        var arguments = ArgumentsFor(profile);
        var line = Encoding.UTF8.GetBytes($"{words}\n");

        // With room for one byte too many, a sound that is too long shows itself and the rest is never waited for.
        var room = new byte[_limits.MostWavBytes - SpeechSound.HeaderBytes + 1];

        // Nothing may come between the start and the try, or a Piper could be left running.
        var piper = Start(arguments);
        int count;
        try
        {
            count = await HearAsync(piper, line, room, cancellationToken);
        }
        catch (Exception failure)
        {
            await EndAsync(piper);
            cancellationToken.ThrowIfCancellationRequested();

            // What the system says can hold the words or a path, so only a reason of ours goes on.
            if (failure is VoiceFailedException) throw;
            throw new VoiceFailedException(VoiceFailure.BrokenOff);
        }

        // It ended by itself, so there is nothing to end and only to let go of.
        using (piper)
            return SoundOf(room.AsSpan(0, count), piper.ExitCode);
    }

    /// <summary>What Piper is started with: the voice, bare samples, and the speaker when there is one.</summary>
    private IReadOnlyList<string> ArgumentsFor(VoiceProfile profile)
    {
        // -P: Python never looks for its parts in the folder it works in. Behind these Piper speaks every option it
        // doesn't know, so nothing else may be here.
        List<string> arguments =
            ["-P", "-m", "piper_tts", "-m", PiperModelFiles.PathOf(_options, profile.Voice), "--output-raw"];
        if (profile.Speaker is { } speaker)
            arguments.AddRange(["-s", speaker.ToString(CultureInfo.InvariantCulture)]);

        return arguments;
    }

    /// <summary>Starts a Piper, or says that it couldn't.</summary>
    private IPiperChild Start(IReadOnlyList<string> arguments)
    {
        try
        {
            return _start(arguments);
        }
        catch (Exception)
        {
            // The system's own error can hold a path, so it isn't passed on.
            throw new VoiceFailedException(VoiceFailure.NotStarted);
        }
    }

    /// <summary>
    /// Gives Piper the words and takes its samples until it has ended by itself. It answers how many bytes came.
    /// </summary>
    private static async Task<int> HearAsync(IPiperChild piper, byte[] line, byte[] room,
        CancellationToken cancellationToken)
    {
        // Emptied beside the rest, since a program whose errors nobody reads stops when their pipe is full.
        _ = DrainAsync(piper.Errors, cancellationToken);

        // A pipe's own read or write can't always be called off, so each wait gives up by itself.
        await TellAsync(piper.Input, line, cancellationToken).WaitAsync(cancellationToken);
        var count = await piper.Output.ReadAtLeastAsync(room, room.Length, throwOnEndOfStream: false, cancellationToken)
            .AsTask().WaitAsync(cancellationToken);
        if (count == room.Length) throw new VoiceFailedException(VoiceFailure.TooLong);

        await piper.WaitForExitAsync(cancellationToken).WaitAsync(cancellationToken);
        return count;
    }

    /// <summary>Gives Piper the words and tells it that was all.</summary>
    private static async Task TellAsync(Stream input, byte[] line, CancellationToken cancellationToken)
    {
        try
        {
            // A short sentence can be held back until the flush or the close, so both are inside too.
            await using (input)
            {
                await input.WriteAsync(line, cancellationToken);
                await input.FlushAsync(cancellationToken);
            }
        }
        catch (IOException)
        {
            // Piper no longer listens. How it ended says why.
        }
    }

    /// <summary>Reads what Piper says of itself and throws it away, since it can hold the words or a path.</summary>
    private static async Task DrainAsync(Stream errors, CancellationToken cancellationToken)
    {
        try
        {
            await errors.CopyToAsync(Stream.Null, cancellationToken);
        }
        catch (Exception)
        {
            // Nobody needs the errors, so nothing that goes wrong with them matters.
        }
    }

    /// <summary>
    /// Ends a Piper that hasn't ended by itself. One that won't go is the reason, whatever came first.
    /// </summary>
    private async Task EndAsync(IPiperChild piper)
    {
        if (await _reaper.EndAsync(piper)) return;

        _logger.Log(LogLevel.Warning, VoiceLogMessage.PiperStillRuns);
        throw new VoiceFailedException(VoiceFailure.StillRunning);
    }

    /// <summary>The sound a Piper that ended by itself has made, or why it made none.</summary>
    private static SpeechSound SoundOf(ReadOnlySpan<byte> samples, int exitCode)
    {
        if (exitCode != 0) throw new VoiceFailedException(VoiceFailure.ExitFailed);
        if (!SpeechSound.TryFromSamples(samples, out var sound)) throw new VoiceFailedException(VoiceFailure.BadSound);
        return sound;
    }
}
