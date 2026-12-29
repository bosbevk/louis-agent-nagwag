using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Changes.Following;

/// <summary>One person or animal that is followed from photo to photo, by where its box is.</summary>
internal sealed class Followed(SpottedBox first, DateTimeOffset? at)
{
    /// <summary>After this many photos in a row without it, it went.</summary>
    private const int GoneAfter = 2;

    /// <summary>On this many photos it was in one spot when it counts as one that never moves.</summary>
    private const int NeverMovedAfter = 10;

    /// <summary>With less than this in common with where it began, it has moved.</summary>
    private const double SameSpot = 0.5;

    /// <summary>With this much in common with its last box, a box is the same one that never moves.</summary>
    private const double StillThere = 0.3;

    /// <summary>How far past the line between two parts somebody has to be to have left the one they were in.</summary>
    private const double PastTheLine = 0.05;

    /// <summary>With no photo of it for this long, whoever is seen next is a new one.</summary>
    private static readonly TimeSpan LongestPause = TimeSpan.FromMinutes(2);

    private readonly ViewArea _began = first.Area;
    private DateTimeOffset? _at = at;
    private int _missed;
    private int _seen = 1;

    /// <summary>Its box on the last photo that showed it.</summary>
    public SpottedBox Box { get; private set; } = first;

    /// <summary>The part of the picture it was last said to be in; none while nothing was said of it.</summary>
    public FirstPlace? Said { get; private set; }

    /// <summary>Whether the last photo showed it.</summary>
    public bool IsSeen => _missed == 0;

    /// <summary>Whether enough photos in a row were without it.</summary>
    public bool IsGone => _missed >= GoneAfter;

    /// <summary>Whether more than one photo showed it.</summary>
    public bool WasSeenTwice => _seen > 1;

    /// <summary>Whether it ever left the spot where it was seen first.</summary>
    public bool HasMoved { get; private set; }

    /// <summary>Whether it was there for many photos and never moved.</summary>
    public bool NeverMoved => !HasMoved && _seen >= NeverMovedAfter;

    /// <summary>The part of the picture its middle is in. On the line it is still the one that was said.</summary>
    public FirstPlace Place
    {
        get
        {
            var middle = Box.Area.Left + Box.Area.Width / 2;
            return Said is { } said && PlaceOf(middle - PastTheLine) <= said && PlaceOf(middle + PastTheLine) >= said
                ? said
                : PlaceOf(middle);
        }
    }

    /// <summary>
    /// Whether this box may be the same one, a photo later. Somebody can be anywhere by then. What never moved is
    /// only where it was, so whoever comes while it is missed isn't taken for it.
    /// </summary>
    public bool MayBe(SpottedBox box) => !NeverMoved || new AreaPair(Box.Area, box.Area).Alike >= StillThere;

    /// <summary>
    /// Whether so much time went by without a photo of it that whoever is seen next is a new one. What never moved is
    /// still the same after any time.
    /// </summary>
    public bool WasLeftAlone(DateTimeOffset? now) => !NeverMoved && now - _at >= LongestPause;

    /// <summary>The next photo shows it here. A box another one touches doesn't tell whether it moved.</summary>
    public void See(SpottedBox box, DateTimeOffset? now, bool isTouched)
    {
        (Box, _at, _missed) = (box, now, 0);
        _seen++;
        HasMoved |= !isTouched && new AreaPair(_began, box.Area).Alike < SameSpot;
    }

    /// <summary>The next photo doesn't show it.</summary>
    public void Miss() => _missed++;

    /// <summary>Something was said of it, with the part it is in now.</summary>
    public void Say() => Said = Place;

    /// <summary>Which third of the view this share from its left side is in.</summary>
    private static FirstPlace PlaceOf(double middle) => middle switch
    {
        < 1.0 / 3 => FirstPlace.Left,
        > 2.0 / 3 => FirstPlace.Right,
        _ => FirstPlace.Middle
    };
}
