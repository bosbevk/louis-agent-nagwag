using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Photos.Losing;

/// <summary>Another guard, with a memory of whether the camera may have taken a photo by the last ask.</summary>
/// <remarks>
/// Decorator (Gang of Four): each guard of a watch's photo says yes or no in its own way, and none of them has to know
/// that what is lost is counted.
/// </remarks>
/// <param name="guard">The guard that decides.</param>
internal sealed class CountedAsks(IAskGuard guard) : IAskGuard
{
    private bool _mayBeTaken;

    /// <inheritdoc />
    public Task<bool> MayAskAsync(CancellationToken ending) => guard.MayAskAsync(ending);

    /// <inheritdoc />
    public void NoteAsked()
    {
        _mayBeTaken = true;
        guard.NoteAsked();
    }

    /// <inheritdoc />
    public void NoteUnderWay() => guard.NoteUnderWay();

    /// <inheritdoc />
    public void NoteNoStill()
    {
        _mayBeTaken = false;
        guard.NoteNoStill();
    }

    /// <summary>
    /// How a failure like this lost a photo on its way here; none when the Eye took none, or said so.
    /// </summary>
    public LossCause? FindLoss(PhotoFailure why) => why switch
    {
        _ when !_mayBeTaken => null,
        PhotoFailure.EyeLost or PhotoFailure.TimedOut => LossCause.Network,
        PhotoFailure.Gone => LossCause.EyeFull,
        PhotoFailure.TooBig or PhotoFailure.NotAPhoto => LossCause.Damaged,
        _ => null
    };
}
