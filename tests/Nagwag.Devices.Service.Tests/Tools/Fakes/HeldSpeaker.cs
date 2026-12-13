using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Speech;
using Nagwag.Devices.Emulators.Speech;

namespace Nagwag.Devices.Service.Tests.Tools.Fakes;

/// <summary>
/// A speaker that keeps playing until the test lets it stop, cancelled or not, so a test can ask for more while it
/// speaks. Like a real one, it returns only once its playback has stopped. Made deaf, it ignores its token and returns
/// normally once the test lets it go.
/// </summary>
internal sealed class HeldSpeaker(bool deaf = false) : ISpeaker
{
    private readonly Lock _gate = new();
    private readonly List<Utterance> _said = [];
    private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _speaking = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The speaker is ok; a held speaker is only ever slow.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PartHealth>>([PartHealth.Ok(DevicePart.Speaker)]);

    /// <summary>Every text it was asked to say, with its volume, in order.</summary>
    public IReadOnlyList<Utterance> Said
    {
        get
        {
            lock (_gate)
                return [.. _said];
        }
    }

    /// <summary>Done once an utterance has reached the speaker and it has started playing.</summary>
    public Task Speaking => _speaking.Task;

    /// <summary>Done once an utterance's token was cancelled, while it plays on until the test lets it stop.</summary>
    public Task Cancelled => _cancelled.Task;

    /// <summary>Lets the playback under way stop, and every utterance after it stop at once.</summary>
    public void LetGo() => _letGo.TrySetResult();

    /// <inheritdoc />
    public async Task SpeakAsync(string text, int volumePercent, CancellationToken cancellationToken)
    {
        var said = new Utterance(text, volumePercent);
        Note(said);
        _speaking.TrySetResult();

        // A cancellation is noted at once, but the sound plays on until the test lets it stop, as a real speaker
        // takes a moment to fall silent; only then does it say it was cancelled.
        await using var noted = cancellationToken.Register(() => _cancelled.TrySetResult());
        await _letGo.Task;
        if (!deaf)
            cancellationToken.ThrowIfCancellationRequested();
    }

    /// <summary>Keeps what it was asked to say, in the order it was asked.</summary>
    private void Note(Utterance said)
    {
        lock (_gate)
            _said.Add(said);
    }
}
