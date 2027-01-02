using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Pictures.Pressing;
using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Running;
using Nagwag.Spotter.RfDetr.Things;

namespace Nagwag.Spotter.RfDetr.Engines;

/// <summary>A model on what it runs on, with as many places of a photo as that is quick enough for.</summary>
/// <param name="model">The model, which this one owns.</param>
/// <param name="pieces">The places it looks at.</param>
/// <param name="limits">What counts as a find.</param>
internal sealed class LookEngine(IRunningModel model, LookPieces pieces, RfDetrLimits limits) : IDisposable
{
    /// <summary>The photo's places as the model takes them, its strip cut off.</summary>
    /// <exception cref="Nagwag.Pictures.Opening.PictureRefusedException">The photo can't be opened.</exception>
    public IReadOnlyList<float[]> Press(PhotoToSpot photo) => PicturePresser.Press(
        photo.Picture.Jpeg.ToArray(), photo.Picture.StripRows, LoadedModel.Side, pieces.All);

    /// <summary>Runs the model on every pressed place, and gives all of it or nothing.</summary>
    public PhotoFinds Look(IReadOnlyList<float[]> squares, CancellationToken cancellationToken)
    {
        var finds = new List<RawFind>();
        var vehicles = new List<SpottedBox>();
        var things = new FoundThings(limits.Things, limits.Join);
        var hasOneOutside = false;
        foreach (var (run, square) in squares.Index())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (dets, labels) = model.Run(InputNumbers.From(square));
            var found = FoundNumbers.Read(
                dets, labels, pieces.All[run], run, limits.FaintScore, limits.Join.CutEdge);
            finds.AddRange(found.Finds);
            // One that two places show stands here twice, which changes nothing of whether a vehicle is there.
            vehicles.AddRange(found.Vehicles);
            hasOneOutside |= found.HasOneOutside;
            things.Add(dets, labels, pieces.All[run], run);
        }

        return new PhotoFinds(finds, vehicles, things, hasOneOutside, pieces.Looked);
    }

    /// <summary>Lets the model go.</summary>
    public void Dispose() => model.Dispose();
}
