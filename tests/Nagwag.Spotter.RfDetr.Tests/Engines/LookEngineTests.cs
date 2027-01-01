using Nagwag.Packs.Watch.Spotting;
using Nagwag.Spotter.RfDetr.Engines;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Tests.Numbers;
using Nagwag.Spotter.RfDetr.Tests.Spotting;

namespace Nagwag.Spotter.RfDetr.Tests.Engines;

/// <summary>An engine looks at the places that are its own, and says so.</summary>
public sealed class LookEngineTests
{
    private static readonly PhotoToSpot Photo = new(1, SpotterRig.Photo, null);

    /// <summary>The processor runs three times and the card six, and each find knows where it was seen.</summary>
    [TestCase(false, 3)]
    [TestCase(true, 6)]
    public void ALook_RunsOnEachOfItsPlaces(bool onTheCard, int runs)
    {
        var pieces = onTheCard ? LookPieces.ForTheCard : LookPieces.ForTheProcessor;
        var model = new StagedModel { Outputs = new Outputs().Box(0, 0.5, 0.5, 0.2, 0.4).Score(0, 1, 0.9) };
        using var engine = new LookEngine(model, pieces, new RfDetrLimits());

        var found = engine.Look(engine.Press(Photo), CancellationToken.None);

        Assert.That(model.Runs, Is.EqualTo(runs));
        Assert.That(found.Finds.Select(find => find.Place), Is.EqualTo(pieces.All));
        Assert.That(found.Looked.Select(one => one.Area), Is.EqualTo(pieces.All));
    }
}
