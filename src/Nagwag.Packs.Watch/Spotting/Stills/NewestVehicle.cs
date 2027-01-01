using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Stills;

/// <summary>
/// The newest photo of the visit that the person finder looked at, while a vehicle is in it, so a car that comes gets a
/// look of its own. No older photo is kept here.
/// </summary>
internal sealed class NewestVehicle
{
    private readonly Lock _gate = new();
    private (EyePhoto Photo, StillFinds Finds)? _newest;
    private long _last = long.MinValue;

    /// <summary>Where the vehicles were that a look was asked for.</summary>
    private IReadOnlyList<SpottedBox> _asked = [];

    /// <summary>Takes in what was found on a photo. One with no vehicle in it lets the one before go.</summary>
    public void Take(EyePhoto photo, StillFinds finds)
    {
        if (finds.Answer is not Spotted { Vehicles: { } found }) return;

        lock (_gate)
        {
            if (photo.CaptureSequence <= _last) return;

            _last = photo.CaptureSequence;
            _newest = found.Count > 0 ? (photo, finds) : null;
        }
    }

    /// <summary>A new visit begins.</summary>
    public void Clear()
    {
        lock (_gate) (_newest, _last, _asked) = (null, long.MinValue, []);
    }

    /// <summary>
    /// Whether it shows a vehicle that counts, in a place no look was asked for yet. So one that stays and that
    /// no model describes has no look after look.
    /// </summary>
    /// <param name="counts">Whether what was found on the photo counts.</param>
    public bool TryAsk(Func<EyePhoto, StillFinds, bool> counts)
    {
        lock (_gate)
        {
            if (_newest is not var (photo, finds) || finds.Answer is not Spotted { Vehicles: { } found }) return false;

            _newest = null;
            if (found.All(box => _asked.Any(one => Overlap.AreAlike(one.Area, box.Area))) || !counts(photo, finds))
                return false;

            _asked = found;
            return true;
        }
    }
}
