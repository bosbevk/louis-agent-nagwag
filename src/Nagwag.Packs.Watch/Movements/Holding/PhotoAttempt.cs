using Nagwag.Devices.Contract.Events;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Holding;

/// <summary>
/// One movement's photo at the camera: why the camera wasn't asked, or how many pictures it was at. Each ask uses up
/// the Eye's event that the look right before it found.
/// </summary>
/// <param name="hold">Looks at the Eye, and remembers the event that was used.</param>
/// <param name="wasHushed">Whether the person asked for quiet since the movement was heard.</param>
/// <param name="pretendOnly">Whether this ask needs a simulated camera.</param>
internal sealed class PhotoAttempt(PhotoLock hold, Func<bool> wasHushed, bool pretendOnly = false) : IAskGuard
{
    private DeviceEventId? _newest;
    private Lazy<Task<EyePhoto?>>? _taking;

    /// <summary>
    /// The movement's one photo: the first caller's take runs, and whoever asks after it has the same photo, or the
    /// same failure.
    /// </summary>
    public Task<EyePhoto?> TakeOnceAsync(Func<Task<EyePhoto?>> take)
    {
        var mine = new Lazy<Task<EyePhoto?>>(take);
        return (Interlocked.CompareExchange(ref _taking, mine, null) ?? mine).Value;
    }

    /// <summary>
    /// When the newest thing moved that the photo has to show, so none asked for before that will do; none when any
    /// will.
    /// </summary>
    public DateTimeOffset? MovedAt { get; init; }

    /// <summary>What the last look said against asking; none when it said nothing against it.</summary>
    public PhotoHold? Hold { get; private set; }

    /// <summary>Whether the camera was asked at all, also when the Eye said no before it took anything.</summary>
    public bool WasAsked { get; private set; }

    /// <summary>Whether the person asked for quiet by now.</summary>
    public bool IsHushed => wasHushed();

    /// <summary>How many pictures the camera was at, or may have been.</summary>
    public int Tries { get; private set; }

    /// <inheritdoc />
    public async Task<bool> MayAskAsync(CancellationToken ending)
    {
        // Only a sensor wakes the Eye, and only the first ask can come before that.
        var look = await (MovedAt is { } movedAt && !WasAsked
            ? hold.LookOnceAwakeAsync(movedAt, ending, pretendOnly)
            : hold.LookAsync(ending, pretendOnly));
        _newest = look.Newest;
        // Quiet is looked at last, since it may have been asked for during the look at the Eye.
        Hold = look.Hold switch
        {
            _ when IsHushed => PhotoHold.Quiet,
            // The first ask used the event up itself, so what became of the event says nothing against another.
            PhotoHold.NoEvent or PhotoHold.UsedEvent when WasAsked => null,
            var against => against
        };
        return Hold is null;
    }

    /// <inheritdoc />
    public void NoteAsked()
    {
        WasAsked = true;
        Tries++;
        hold.Use(_newest);
    }

    /// <inheritdoc />
    public void NoteUnderWay() => hold.WhenUnderWay?.Invoke();

    /// <inheritdoc />
    public void NoteNoStill() => Tries--;
}
