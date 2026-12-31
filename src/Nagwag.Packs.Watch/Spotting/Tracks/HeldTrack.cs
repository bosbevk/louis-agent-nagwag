using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Tracks;

/// <summary>One track as the tracker keeps it, which changes each time it is found again.</summary>
/// <param name="id">The tracker's number for it.</param>
/// <param name="box">The box it was first found in.</param>
/// <param name="takenAt">The steady time of that still.</param>
internal sealed class HeldTrack(long id, SpottedBox box, long takenAt)
{
    /// <summary>Shares of pixels don't come out exact, so a hair over still counts as the same.</summary>
    private const double Hair = 1e-9;

    private double _narrowest = box.Area.Width;
    private double _widest = box.Area.Width;
    private bool _isMissed;

    /// <summary>The tracker's number for it.</summary>
    public long Id { get; } = id;

    /// <summary>A person or an animal, which it stays for as long as it lasts.</summary>
    public SpottedKind Kind { get; } = box.Kind;

    /// <summary>Where it was when it was last found.</summary>
    public ViewArea Area { get; private set; } = box.Area;

    /// <summary>The steady time of the still it was last found in.</summary>
    public long SeenAt { get; private set; } = takenAt;

    /// <summary>The steady time of the still it was last doubted at, or none.</summary>
    public long? DoubtedAt { get; private set; }

    /// <summary>Says that at this still it may have been taken for another.</summary>
    public void Doubt(long at) => DoubtedAt = at;

    /// <summary>Says that a look which would have shown it didn't.</summary>
    public void Miss() => _isMissed = true;

    /// <summary>Moves it to where it was found, doubting it when it may be somebody else.</summary>
    public void SeeAgain(ViewArea area, long at, TimeSpan unseen, TrackLimits limits)
    {
        var narrowest = Math.Min(_narrowest, area.Width);
        var widest = Math.Max(_widest, area.Width);
        var isDoubtful = _isMissed
            || unseen > limits.EndsAfter
            || Overlap.CountShare(Area, area) <= Hair
            || HasChanged(Area.Height, area.Height, limits.HeightChange)
            || HasChanged(narrowest, widest, limits.WidthChange);
        if (isDoubtful)
            Doubt(at);

        // Widths are counted since the last doubt, so a box that widens little by little is doubted too.
        (_narrowest, _widest) = isDoubtful ? (area.Width, area.Width) : (narrowest, widest);
        _isMissed = false;
        Area = area;
        SeenAt = at;
    }

    /// <summary>What is told of it for one still.</summary>
    public LocalTrack Tell(bool isSeen, TimeSpan unseen) => new(Id, Kind, Area, isSeen, unseen, DoubtedAt);

    /// <summary>Whether one of two sides is more than so many times the other.</summary>
    private static bool HasChanged(double one, double other, double most) =>
        Math.Max(one, other) > Math.Min(one, other) * most + Hair;
}
