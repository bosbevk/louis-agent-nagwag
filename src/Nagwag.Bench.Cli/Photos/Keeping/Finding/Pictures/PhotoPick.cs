using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;

namespace Nagwag.Bench.Cli.Photos.Keeping.Finding.Pictures;

/// <summary>
/// Which of the fitting photos are shown: all of them while one page holds them. Of more, each moment has one before
/// any has another, the newest moments first, so a person never gets twelve of the same second.
/// </summary>
/// <param name="Photos">They, the oldest first.</param>
/// <param name="MoreMoments">How many moments none of them shows.</param>
internal sealed record PhotoPick(IReadOnlyList<FittingPhoto> Photos, int MoreMoments)
{
    /// <summary>How long one moment lasts, from its first photo.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromSeconds(30);

    /// <summary>Picks from these.</summary>
    public static PhotoPick Of(IEnumerable<FittingPhoto> fitting)
    {
        var moments = Split(fitting);
        var shown = moments.TakeLast(PhotoSearch.MostPhotos).ToList();
        var inTurn = shown.AsEnumerable().Reverse()
            .SelectMany(moment => moment.Select((photo, at) => (Photo: photo, Turn: FindTurn(at, moment.Count))))
            .OrderBy(one => one.Turn).Take(PhotoSearch.MostPhotos).Select(one => one.Photo);
        return new PhotoPick([.. inTurn.OrderBy(photo => photo.At)], moments.Count - shown.Count);
    }

    /// <summary>
    /// When the photo at this place of its moment is picked: the first, then the last, which differs most from it, and
    /// then those between.
    /// </summary>
    private static int FindTurn(int at, int count)
    {
        if (at == 0) return 0;
        return at == count - 1 ? 1 : at + 1;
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
