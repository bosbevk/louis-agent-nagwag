using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Emulators.Health;

namespace Nagwag.Devices.Emulators.Speech;

/// <summary>
/// A speaker with no hardware behind it. It plays at once, so each utterance is done the moment it is said, and it
/// keeps every utterance with its volume for a test to read. Its health is ok until a test sets a failure.
/// </summary>
/// <remarks>
/// Fowler's fake: a working object that takes a shortcut, here a list kept in memory instead of sound. It keeps the
/// same contract as the real speaker's driver, so the tool and its tests are proved before any hardware exists.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendSpeaker : ISpeaker
{
    private readonly Lock _gate = new();
    private readonly PretendHealth _health = new(DevicePart.Speaker);
    private readonly List<Utterance> _said = [];

    /// <summary>Every utterance said so far, with its volume, in order, as a copy.</summary>
    public IReadOnlyList<Utterance> Said
    {
        get
        {
            lock (_gate)
                return [.. _said];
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
}
