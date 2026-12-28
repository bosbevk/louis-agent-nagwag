using Nagwag.Devices.Contract.Events;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Holding;

/// <summary>
/// One turn at the camera for a movement's photo: why the camera wasn't asked, or how many times it was. Each ask uses
/// up the Eye's event that the look right before it found.
/// </summary>
/// <param name="hold">Looks at the Eye, and remembers the event that was used.</param>
internal sealed class PhotoAttempt(PhotoLock hold) : IAskGuard
{
    private DeviceEventId? _newest;

    /// <summary>What the last look said against asking; none when it said nothing against it.</summary>
    public PhotoHold? Hold { get; private set; }

    /// <summary>How many times the camera was asked in this turn.</summary>
    public int Tries { get; private set; }

    /// <inheritdoc />
    public async Task<bool> MayAskAsync(CancellationToken ending)
    {
        var look = await hold.LookAsync(ending);
        _newest = look.Newest;
        // The first try used the event up itself, so what became of the event says nothing against a second.
        var isItsOwn = Tries > 0 && look.Hold is PhotoHold.NoEvent or PhotoHold.UsedEvent;
        Hold = isItsOwn ? null : look.Hold;
        return Hold is null;
    }

    /// <inheritdoc />
    public void NoteAsked()
    {
        Tries++;
        hold.Use(_newest);
    }
}
