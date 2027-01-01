using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Bar;
using Nagwag.Bench.Cli.Messages.Bar.Holes;
using Nagwag.Bench.Cli.Messages.Bar.Holes.Looked;

namespace Nagwag.Bench.Cli.Bar;

/// <summary>Writes the bar's one line, as much of it as the window has room for.</summary>
internal static class BarWords
{
    /// <summary>
    /// The fullest line that fits. A narrow window loses first how many weren't looked at, then the reason, the
    /// percentage and the photos, and never the money.
    /// </summary>
    /// <param name="spent">What was spent, in words.</param>
    /// <param name="photos">How the photos fared.</param>
    /// <param name="width">How many letters fit on a row of the window.</param>
    public static string Write(string spent, PhotoTally photos, int width)
    {
        // The chat keeps a row's last cell free, and leaves out a line that needs it.
        var fitting = DescribePhotos(photos).Select(words => PutBeside(spent, words))
            .FirstOrDefault(line => line.Length < width);
        return fitting ?? spent;
    }

    /// <summary>What there is to say of the photos, the fullest first; nothing before the first one is taken.</summary>
    private static IReadOnlyList<string> DescribePhotos(PhotoTally photos)
    {
        var fared = DescribeFared(photos);
        if (photos.NotLooked == 0 || fared is not [var fullest, ..]) return fared;

        var looked = new NotLookedHoles(fullest, photos.NotLooked);
        return [MessageText.Format(BarUserText.NotLooked, looked), .. fared];
    }

    /// <summary>The words on what arrived and what was lost, the fullest first.</summary>
    private static IReadOnlyList<string> DescribeFared(PhotoTally photos) => photos switch
    {
        { IsUnknown: true } => [MessageText.Format(BarUserText.MayBeMissing)],
        { Lost: > 0 } => DescribeLost(photos),
        { Taken: > 0 } => [DescribeNoneLost(photos.Taken)],
        _ => []
    };

    /// <summary>The words on lost photos: with the reason, without it, and without the percentage too.</summary>
    private static IReadOnlyList<string> DescribeLost(PhotoTally photos)
    {
        var counts = new LostHoles(photos.Lost, photos.Taken);
        var lost = MessageText.Format(BarUserText.Lost, counts);
        var share = new SuccessHoles(lost, photos.FindPercentArrived());
        var success = MessageText.Format(BarUserText.Success, share);
        if (string.IsNullOrWhiteSpace(photos.LastReason)) return [success, lost];

        var why = new ReasonHoles(success, photos.LastReason);
        return [MessageText.Format(BarUserText.Reason, why), success, lost];
    }

    /// <summary>The words on photos that all arrived.</summary>
    private static string DescribeNoneLost(int taken)
    {
        var all = new NoneLostHoles(taken);
        return MessageText.Format(BarUserText.NoneLost, all);
    }

    /// <summary>The whole line, the money first.</summary>
    private static string PutBeside(string spent, string photos)
    {
        var halves = new BesideHoles(spent, photos);
        return MessageText.Format(BarUserText.Beside, halves);
    }
}
