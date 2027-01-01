using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr.Numbers;

/// <summary>Reads the model's two outputs of one run into what was found, set into the whole view.</summary>
internal static class FoundNumbers
{
    private const int Rows = 300;

    /// <summary>A box is four numbers: its middle across and down, its width and its height.</summary>
    private const int Sides = 4;

    /// <summary>The last piece's thirds aren't exact, so a hair short of the photo's side is its side.</summary>
    private const double Hair = 1e-9;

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
        Check(dets, Sides);
        Check(labels, DetrClasses.Count);

        var finds = new List<RawFind>();
        var vehicles = new List<SpottedBox>();
        var hasOneOutside = false;
        for (var row = 0; row < Rows; row++)
        {
            var scores = labels.Numbers.AsSpan(row * DetrClasses.Count, DetrClasses.Count);
            var said = dets.Numbers.AsSpan(row * Sides, Sides);
            var vehicle = FindBest(scores, DetrClasses.AnyVehicle, SpottedKind.Vehicle);
            var surest = ScoreOf(scores[vehicle]);
            if (surest >= lowest &&
                SetInView(SpottedKind.Vehicle, said, place, surest, cutEdge) is { Box: var drawn })
                vehicles.Add(drawn with { Name = DetrClasses.NameOf(vehicle) });

            var best = FindBest(scores, DetrClasses.Person, SpottedKind.Person, SpottedKind.Animal);
            // A row an animal wins may still hold a person, and where a find might be one, doubt keeps it.
            int[] ofOurs = best == DetrClasses.Person ? [best] : [best, DetrClasses.Person];
            foreach (var number in ofOurs)
            {
                var score = ScoreOf(scores[number]);
                if (score < lowest)
                    continue;

                var leads = !scores.ContainsAnyInRange(MathF.BitIncrement(scores[number]), float.MaxValue);
                var find = SetInView(DetrClasses.KindOf(number)!.Value, said, place, score, cutEdge);
                hasOneOutside |= find is null;
                if (find is null)
                    continue;

                var box = find.Box with { Animal = DetrClasses.AnimalOf(number) };
                finds.Add(find with { Box = box, Run = run, LeadsItsRow = leads });
            }
        }

        return new FoundInRun(finds, hasOneOutside, vehicles);
    }

    /// <summary>What the model wrote for a class as a score from 0 to 1.</summary>
    private static double ScoreOf(float written) => 1 / (1 + Math.Exp(-written));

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

    /// <summary>
    /// A row's box, said in shares of the place, as a find in the whole view, or none when it has no part in the view.
    /// </summary>
    private static RawFind? SetInView(
        SpottedKind kind, ReadOnlySpan<float> said, ViewArea place, double score, double cutEdge)
    {
        double left = said[0] - (said[2] / 2), right = said[0] + (said[2] / 2);
        double top = said[1] - (said[3] / 2), bottom = said[1] + (said[3] / 2);
        double leftInView = place.Left + (left * place.Width), rightInView = place.Left + (right * place.Width);
        double topInView = place.Top + (top * place.Height), bottomInView = place.Top + (bottom * place.Height);
        if (!SpottedBox.ReachesTheView(leftInView, topInView, rightInView, bottomInView))
            return null;

        var box = SpottedBox.FromEdges(kind, leftInView, topInView, rightInView, bottomInView, score);

        // The pieces are as high as the photo, so only their left and right sides can cut it.
        var isCut = (place.Left > 0 && left <= cutEdge) ||
            (place.Left + place.Width < 1 - Hair && right >= 1 - cutEdge);
        return new RawFind(box, Run: 0, isCut, LeadsItsRow: false);
    }
}
