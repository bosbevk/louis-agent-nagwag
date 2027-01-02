using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Awake.Fast;

/// <summary>
/// Stands in for the disk: it was full for the second, the fourth and the sixth photo, and counts for itself what came.
/// </summary>
/// <param name="hangsAt">The number of a photo whose write goes on until it is let go; none by itself.</param>
internal sealed class LosingKeeper(int hangsAt = 0) : IPhotoKeeper
{
    /// <summary>How many photos the disk had no room for, once the sixth came.</summary>
    public const int Lost = 3;

    private readonly TaskCompletionSource<LossCause?> _hanging =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private int _came;

    /// <summary>How many photos came, the lost ones too.</summary>
    public int Came => Volatile.Read(ref _came);

    /// <summary>The write that hangs is over, and its photo is on the disk.</summary>
    public void LetGo() => _hanging.TrySetResult(null);

    /// <inheritdoc />
    public Task<LossCause?> KeepAsync(PhotoEvent during, EyePhoto photo)
    {
        var number = Interlocked.Increment(ref _came);
        if (number == hangsAt) return _hanging.Task;

        return Task.FromResult<LossCause?>(number is 2 or 4 or 6 ? LossCause.DiskFull : null);
    }

    /// <inheritdoc />
    public void NoteRead(WatchPhotoRead read)
    {
    }

    /// <inheritdoc />
    public void NoteLost(PhotoEvent during, IReadOnlyList<PhotoLoss> losses)
    {
    }

    /// <inheritdoc />
    public void KeepScene(PhotoScene scene)
    {
    }
}
