using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Packs.Watch.Spotting.Changes.Following;

/// <summary>
/// The places where a box came and went without moving. Where that happened twice the box may be a thing that passes
/// for somebody now and then.
/// </summary>
internal sealed class WaveringPlaces
{
    /// <summary>A place wavers once this many went there.</summary>
    private const int TimesGone = 2;

    /// <summary>With this much of two boxes in common they are at one place.</summary>
    private const double SamePlace = 0.3;

    /// <summary>The most it remembers, the latest ones, so a photo with no time can't let it grow.</summary>
    private const int MostKept = 50;

    /// <summary>After this long it is forgotten that one went.</summary>
    private static readonly TimeSpan KeptFor = TimeSpan.FromMinutes(10);

    private readonly List<(ViewArea Area, DateTimeOffset? At)> _gone = [];

    /// <summary>One went from here, without having moved.</summary>
    public void Note(ViewArea area, DateTimeOffset? at)
    {
        if (_gone.Count == MostKept) _gone.RemoveAt(0);
        _gone.Add((area, at));
    }

    /// <summary>Whether one more box here needs more to be believed.</summary>
    public bool Has(ViewArea area, DateTimeOffset? now) =>
        _gone.Count(one => !(now - one.At > KeptFor) && new AreaPair(one.Area, area).Alike >= SamePlace) >= TimesGone;
}
