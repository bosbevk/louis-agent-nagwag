using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Spotting.Changes;

/// <summary>Somebody or an animal in view now, or one that only the last photos missed.</summary>
/// <param name="Who">Which of the two.</param>
/// <param name="Area">Where it was on the last photo that showed it.</param>
/// <param name="Place">The part of the picture that is.</param>
/// <param name="NeverMoved">
/// Whether it was there for many photos and never moved. It may be a picture on a shelf, and it may be somebody who
/// sits still, so it is no reason to stop looking.
/// </param>
public sealed record SeenThing(SpottedKind Who, ViewArea Area, FirstPlace Place, bool NeverMoved);
