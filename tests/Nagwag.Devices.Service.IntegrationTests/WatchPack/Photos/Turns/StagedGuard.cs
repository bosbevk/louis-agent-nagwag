using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Photos.Turns;

/// <summary>
/// A guard before the camera that answers as a test says, and counts how often it was looked at and the camera asked.
/// </summary>
/// <param name="look">What it answers to a look, by the number of that look.</param>
internal sealed class StagedGuard(Func<int, CancellationToken, Task<bool>> look) : IAskGuard
{
    private int _looks;
    private int _asks;

    /// <summary>One that lets every ask through.</summary>
    public StagedGuard() : this((_, _) => Task.FromResult(true))
    {
    }

    /// <summary>How often it was looked at.</summary>
    public int Looks => Volatile.Read(ref _looks);

    /// <summary>How often it was told that the camera is asked.</summary>
    public int Asks => Volatile.Read(ref _asks);

    /// <inheritdoc />
    public Task<bool> MayAskAsync(CancellationToken ending) => look(Interlocked.Increment(ref _looks), ending);

    /// <inheritdoc />
    public void NoteAsked() => Interlocked.Increment(ref _asks);

    /// <inheritdoc />
    public void NoteNoStill()
    {
    }
}
