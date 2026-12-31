using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;

namespace Nagwag.Bench.Cli.Photos.Keeping.Finding.Pictures;

/// <summary>
/// Which of many fitting photos are shown: one or two of each moment, the newest moments first, so a person never gets
/// twenty of the same second.
/// </summary>
/// <param name="Photos">They, the oldest first.</param>
/// <param name="MoreMoments">How many moments none of them shows.</param>
internal sealed record PhotoPick(IReadOnlyList<FittingPhoto> Photos, int MoreMoments)
{
    /// <summary>How long one moment lasts, from its first photo.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromSeconds(30);

    /// <summary>How far apart two photos of one moment are at least, or they show the same.</summary>
    private static readonly TimeSpan Apart = TimeSpan.FromSeconds(5);

    /// <summary>Picks from these.</summary>
    public static PhotoPick Of(IEnumerable<FittingPhoto> fitting)
    {
        var moments = Split(fitting);
        var shown = moments.TakeLast(PhotoSearch.MostPhotos).ToList();
        // Each moment has one before any has two.
        var seconds = shown.AsEnumerable().Reverse().Where(moment => moment[^1].At - moment[0].At >= Apart)
            .Take(PhotoSearch.MostPhotos - shown.Count).Select(moment => moment[^1]);
        return new PhotoPick([.. shown.Select(moment => moment[0]).Concat(seconds).OrderBy(photo => photo.At)],
            moments.Count - shown.Count);
    }

    /// <summary>The photos by moment, each of one event, the oldest first.</summary>
    private static List<List<FittingPhoto>> Split(IEnumerable<FittingPhoto> fitting)
    {
        List<List<FittingPhoto>> moments = [];
        foreach (var photo in fitting.GroupBy(photo => photo.Place).SelectMany(one => one.OrderBy(photo => photo.At)))
        {
            if (moments is [.., var last] && last[0].Place == photo.Place && photo.At - last[0].At < Moment)
                last.Add(photo);
            else moments.Add([photo]);
        }

        return [.. moments.OrderBy(moment => moment[0].At)];
    }
}
