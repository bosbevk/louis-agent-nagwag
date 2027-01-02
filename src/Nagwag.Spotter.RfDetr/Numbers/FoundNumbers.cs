using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Numbers;

/// <summary>Reads the model's two outputs of one run into what was found, set into the whole view.</summary>
internal static class FoundNumbers
{
    /// <summary>How many rows each output has.</summary>
    public const int Rows = 300;

    /// <summary>
    /// All of ours in these outputs that scores at least <paramref name="lowest"/>, from a run that looked at
    /// <paramref name="place"/>. A box whose edge is as near a piece's side as <paramref name="cutEdge"/>, a share of
    /// the piece's width, counts as cut by it.
    /// </summary>
    /// <exception cref="InvalidDataException">
    /// An output has another shape than ours, or holds a number that isn't finite.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">A box is less than nothing wide or high.</exception>
    public static FoundInRun Read(
        TensorValues dets, TensorValues labels, ViewArea place, int run, double lowest, double cutEdge)
    {
        Check(dets, PlacedRow.Sides);
        Check(labels, DetrClasses.Count);

        var finds = new List<RawFind>();
        var vehicles = new List<SpottedBox>();
        var hasOneOutside = false;
        for (var row = 0; row < Rows; row++)
        {
            var scores = labels.Numbers.AsSpan(row * DetrClasses.Count, DetrClasses.Count);
            var placed = PlacedRow.Of(dets.Numbers.AsSpan(row * PlacedRow.Sides, PlacedRow.Sides), place, cutEdge);
            var vehicle = FindBest(scores, DetrClasses.AnyVehicle, SpottedKind.Vehicle);
            var surest = ScoreOf(scores[vehicle]);
            if (surest >= lowest && placed is { } drawn)
                vehicles.Add(drawn.ToBox(SpottedKind.Vehicle, surest) with { Name = DetrClasses.NameOf(vehicle) });

            var best = FindBest(scores, DetrClasses.Person, SpottedKind.Person, SpottedKind.Animal);
            // A row an animal wins may still hold a person, and where a find might be one, doubt keeps it.
            int[] ofOurs = best == DetrClasses.Person ? [best] : [best, DetrClasses.Person];
            foreach (var number in ofOurs)
            {
                var score = ScoreOf(scores[number]);
                if (score < lowest)
                    continue;

                hasOneOutside |= placed is null;
                if (placed is not { } seen)
                    continue;

                var leads = !scores.ContainsAnyInRange(MathF.BitIncrement(scores[number]), float.MaxValue);
                var box = seen.ToBox(DetrClasses.KindOf(number)!.Value, score) with
                {
                    Animal = DetrClasses.AnimalOf(number)
                };
                finds.Add(new RawFind(box, run, place, seen.IsCut, leads));
            }
        }

        return new FoundInRun(finds, hasOneOutside, vehicles);
    }

    /// <summary>What the model wrote for a class as a score from 0 to 1.</summary>
    public static double ScoreOf(float written) => 1 / (1 + Math.Exp(-written));

    /// <summary>Refuses an output that isn't 300 rows of this width, all finite, for one photo.</summary>
    private static void Check(TensorValues values, int width)
    {
        var isOurs = values.Shape is [.., Rows, var last] && last == width && values.Numbers.Length == Rows * width;
        if (!isOurs || !values.Numbers.All(float.IsFinite))
            throw new InvalidDataException();
    }

    /// <summary>The class of these kinds that scores highest in a row, and the first one when none does.</summary>
    private static int FindBest(ReadOnlySpan<float> scores, int first, params ReadOnlySpan<SpottedKind> kinds)
    {
        var best = first;
        for (var number = 0; number < scores.Length; number++)
        {
            if (DetrClasses.KindOf(number) is { } kind && kinds.Contains(kind) && scores[number] > scores[best])
                best = number;
        }

        return best;
    }
}
