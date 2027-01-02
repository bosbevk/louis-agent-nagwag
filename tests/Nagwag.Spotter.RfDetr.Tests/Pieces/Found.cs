using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Numbers;
using Nagwag.Spotter.RfDetr.Pieces;

namespace Nagwag.Spotter.RfDetr.Tests.Pieces;

/// <summary>Finds as the tests write them: edges in shares of the whole view, a score and the run that saw.</summary>
internal static class Found
{
    /// <summary>A person, seen by this run on the processor's places.</summary>
    public static RawFind Person(
        double left, double top, double right, double bottom, double score, int run = 0, bool cut = false) =>
        Of(SpottedKind.Person, left, top, right, bottom, score, run, cut);

    /// <summary>An animal.</summary>
    public static RawFind Animal(
        double left, double top, double right, double bottom, double score, int run = 0, bool cut = false) =>
        Of(SpottedKind.Animal, left, top, right, bottom, score, run, cut);

    /// <summary>
    /// Somebody from here to there as each piece shows them, whom the whole view missed. The more of them a piece shows
    /// the surer it is, and it finds no sliver.
    /// </summary>
    public static IReadOnlyList<RawFind> InPieces(LookPieces pieces, double left, double right)
    {
        var seen = new List<RawFind>();
        foreach (var (run, place) in pieces.All.Index().Skip(1))
        {
            var (from, to) = (Math.Max(left, place.Left), Math.Min(right, place.Left + place.Width));
            var score = 0.5 + (0.4 * (to - from) / (right - left));
            if (to - from > ViewArea.ShortestSide)
                seen.Add(Person(from, 0.20, to, 0.80, score, cut: from > left || to < right) with
                {
                    Run = run,
                    Place = place
                });
        }

        return seen;
    }

    /// <summary>The same find with the animal's name.</summary>
    public static RawFind Named(this RawFind find, AnimalKind name) =>
        find with { Box = find.Box with { Animal = name } };

    /// <summary>A find that leads its row, as a box's must.</summary>
    private static RawFind Of(
        SpottedKind kind, double left, double top, double right, double bottom, double score, int run, bool cut) =>
        new(SpottedBox.FromEdges(kind, left, top, right, bottom, score), run, LookPieces.ForTheProcessor.All[run], cut,
            LeadsItsRow: true);
}
