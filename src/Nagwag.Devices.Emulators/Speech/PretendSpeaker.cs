using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Emulators.Health;

namespace Nagwag.Devices.Emulators.Speech;

/// <summary>
/// A speaker with no hardware behind it: words are done the moment they are said, and a sound takes as long as it
/// lasts. It keeps each with its volume for a test to read, and its health is ok until a test sets a failure.
/// </summary>
/// <remarks>
/// Fowler's fake: a working object that takes a shortcut, here a list kept in memory instead of sound. It keeps the
/// same contract as the real speaker's driver, so the tool and its tests are proved before any hardware exists.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendSpeaker : ISpeaker
{
    /// <summary>The loudest a sound can be played, since a volume is a percentage.</summary>
    private const int LoudestPercent = 100;

    private readonly Lock _gate = new();
    private readonly PretendHealth _health = new(DevicePart.Speaker);
    private readonly List<Utterance> _said = [];
    private readonly List<PlayedSound> _played = [];
    private HeldSound? _nextHold;
    private bool _isPlaying;

    /// <summary>Every utterance said so far, with its volume, in order, as a copy.</summary>
    public IReadOnlyList<Utterance> Said
    {
        get
        {
            lock (_gate)
                return [.. _said];
        }
    }

    /// <summary>The clock a sound is timed by.</summary>
    public TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <summary>Whether a sound is being heard right now.</summary>
    public bool IsPlaying
    {
        get
        {
            lock (_gate)
                return _isPlaying;
        }
    }

    /// <summary>
    /// Every sound played, once it is over, in order, with its volume and whether it was heard to its end, as a copy.
    /// </summary>
    public IReadOnlyList<PlayedSound> Played
    {
        get
        {
            lock (_gate)
                return [.. _played];
        }
    }

    /// <summary>Holds the next sound, so it goes on until the test ends it.</summary>
    public HeldSound Hold()
    {
        var held = new HeldSound();
        lock (_gate)
            _nextHold = held;

        return held;
    }

    /// <summary>
    /// Plays a sound for as long as it lasts, and is done once the speaker is silent. A cancellation cuts it off.
    /// </summary>
    public async Task PlayAsync(SpeechSound sound, int volumePercent, CancellationToken cancellationToken)
    {
        // A caller that has already given up gets no sound, and nothing is kept.
        cancellationToken.ThrowIfCancellationRequested();

        // A volume that is no percentage is the caller's mistake, so it is refused before the speaker is looked at.
        ArgumentOutOfRangeException.ThrowIfNegative(volumePercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(volumePercent, LoudestPercent);

        // A speaker a test failed plays nothing: the sound fails as a real driver's does, naming the speaker.
        if (_health.FaultOf(DevicePart.Speaker) is { } fault)
            throw fault;

        var held = Begin();
        var wasWhole = false;
        try
        {
            await WaitForEndAsync(sound, held, cancellationToken);
            wasWhole = true;
        }
        finally
        {
            // However the sound ended, the speaker is silent and says so before the caller hears back.
            End(new PlayedSound(sound, volumePercent, wasWhole));
        }
    }

    /// <summary>Makes the speaker answer this health from now on.</summary>
    public void Answer(PartHealth health) => _health.Answer(health);

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        _health.CheckAsync(cancellationToken);

    /// <inheritdoc />
    public Task SpeakAsync(string text, int volumePercent, CancellationToken cancellationToken)
    {
        // A caller that has already given up gets no utterance, and nothing is kept.
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled(cancellationToken);

        // A speaker a test failed says nothing: the utterance fails as a real driver's does, naming the speaker.
        if (_health.FaultOf(DevicePart.Speaker) is { } fault)
            return Task.FromException(fault);

        var said = new Utterance(text, volumePercent);
        lock (_gate)
            _said.Add(said);

        return Task.CompletedTask;
    }

    /// <summary>
    /// Starts a sound and takes the hold waiting for it, if any. One sound at a time: a second is refused.
    /// </summary>
    private HeldSound? Begin()
    {
        lock (_gate)
        {
            if (_isPlaying)
                throw new InvalidOperationException();

            _isPlaying = true;
            var held = _nextHold;
            _nextHold = null;
            return held;
        }
    }

    /// <summary>Waits for as long as the sound lasts, or until a test lets a held one go.</summary>
    private async Task WaitForEndAsync(SpeechSound sound, HeldSound? held, CancellationToken cancellationToken)
    {
        if (held is null)
        {
            await Task.Delay(sound.Duration, Clock, cancellationToken);
            return;
        }

        // A held speaker hears of the cut-off only once it is let go, as one still falling silent would.
        await held.WaitAsync();
        cancellationToken.ThrowIfCancellationRequested();
    }

    /// <summary>Falls silent and keeps the sound, in one step, so nobody sees one without the other.</summary>
    private void End(PlayedSound played)
    {
        lock (_gate)
        {
            _isPlaying = false;
            _played.Add(played);
        }
    }
}
