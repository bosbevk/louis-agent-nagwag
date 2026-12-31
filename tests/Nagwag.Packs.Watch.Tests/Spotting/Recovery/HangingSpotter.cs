using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Tests.Spotting.Recovery;

/// <summary>A spotter whose looks hang, deaf to being stopped, until a test ends them.</summary>
internal sealed class HangingSpotter : ISpotter, IAsyncDisposable
{
    private readonly TaskCompletionSource _end = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _timesLetGo;
    private int _forgotten;

    /// <summary>Whether a look hangs, or answers at once.</summary>
    public bool Hangs { get; init; } = true;

    /// <summary>Ends when it is let go.</summary>
    public Task LetGo => _letGo.Task;

    /// <summary>How many times it was let go.</summary>
    public int TimesLetGo => Volatile.Read(ref _timesLetGo);

    /// <summary>How many times it was told to forget.</summary>
    public int Forgotten => Volatile.Read(ref _forgotten);

    /// <summary>Ends every look that hangs.</summary>
    public void End() => _end.TrySetResult();

    /// <inheritdoc />
    public async Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        if (Hangs)
            await _end.Task;

        return new Spotted(photo.Number, photo.TakenAt, [], CallsForALook: false, photo.Care, []);
    }

    /// <inheritdoc />
    public void Forget() => Interlocked.Increment(ref _forgotten);

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        Interlocked.Increment(ref _timesLetGo);
        _letGo.TrySetResult();
        return ValueTask.CompletedTask;
    }
}
