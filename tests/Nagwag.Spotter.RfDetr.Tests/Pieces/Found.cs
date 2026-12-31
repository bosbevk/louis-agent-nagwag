using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Numbers;

namespace Nagwag.Spotter.RfDetr.Tests.Pieces;

/// <summary>Finds as the tests write them: edges in shares of the whole view, a score and the run that saw.</summary>
internal static class Found
{
    /// <summary>A person.</summary>
    public static RawFind Person(
        double left, double top, double right, double bottom, double score, int run = 0, bool cut = false) =>
        Of(SpottedKind.Person, left, top, right, bottom, score, run, cut);

    /// <summary>An animal.</summary>
    public static RawFind Animal(
        double left, double top, double right, double bottom, double score, int run = 0, bool cut = false) =>
        Of(SpottedKind.Animal, left, top, right, bottom, score, run, cut);

    /// <summary>The same find with the animal's name.</summary>
    public static RawFind Named(this RawFind find, AnimalKind name) =>
        find with { Box = find.Box with { Animal = name } };

    /// <summary>A find that leads its row, as a box's must.</summary>
    private static RawFind Of(
        SpottedKind kind, double left, double top, double right, double bottom, double score, int run, bool cut) =>
        new(SpottedBox.FromEdges(kind, left, top, right, bottom, score), run, cut, LeadsItsRow: true);
}
