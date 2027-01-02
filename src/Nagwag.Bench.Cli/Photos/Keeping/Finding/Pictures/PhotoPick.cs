using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;

namespace Nagwag.Bench.Cli.Photos.Keeping.Finding.Pictures;

/// <summary>
/// Which of the fitting photos are shown: all of them while one page holds them. Of more, each moment has one before
/// any has another, the newest moments first, so a person never gets twelve of the same second. Of a car or an animal
/// only one of every few seconds is shown.
/// </summary>
/// <param name="Photos">They, the oldest first, or the nearest to the one time asked for.</param>
/// <param name="MoreMoments">How many moments none of them shows.</param>
internal sealed record PhotoPick(IReadOnlyList<FittingPhoto> Photos, int MoreMoments)
{
    /// <summary>How long one moment lasts, from its first photo.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromSeconds(30);

    /// <summary>How long after a photo of a car the next one is shown. Looks come a bit under 3 s apart.</summary>
    private static readonly TimeSpan FewSeconds = TimeSpan.FromSeconds(2.5);

    /// <summary>Picks from these.</summary>
    public static PhotoPick Of(IEnumerable<FittingPhoto> fitting)
    {
        var moments = Split(Thin(fitting));
        var shown = moments.TakeLast(PhotoSearch.MostPhotos).ToList();
        var inTurn = shown.AsEnumerable().Reverse()
            .SelectMany(moment => moment.Select((photo, at) => (Photo: photo, Turn: FindTurn(at, moment.Count))))
            .OrderBy(one => one.Turn).Take(PhotoSearch.MostPhotos).Select(one => one.Photo);
        return new PhotoPick([.. inTurn.OrderBy(photo => photo.At)], moments.Count - shown.Count);
    }

    /// <summary>Picks those taken nearest to this time of day, the nearest first, of two alike the newest.</summary>
    public static PhotoPick Near(IEnumerable<FittingPhoto> fitting, TimeOnly moment)
    {
        var nearest = fitting.OrderBy(photo => (photo.At.TimeOfDay - moment.ToTimeSpan()).Duration())
            .ThenByDescending(photo => photo.At).Take(PhotoSearch.MostPhotos);
        return new PhotoPick([.. nearest], MoreMoments: 0);
    }

    /// <summary>
    /// When the photo at this place of its moment is picked: the first, then the last, which differs most from it, and
    /// then those between, the middle one before the quarters and so on.
    /// </summary>
    private static int FindTurn(int at, int count)
    {
        if (at == 0) return 0;

        var (last, turn) = (count - 1, 1);
        // Each turn halves the gaps, until the photo is the one nearest to where a gap is cut.
        for (var parts = 1; at != Math.Round(Math.Round((double)at * parts / last) * last / parts); parts *= 2) turn++;
        return turn;
    }

    /// <summary>
    /// These without the photos of a thing that come right after another of it. One that the finder looked at goes
    /// before one it didn't, since only that has boxes.
    /// </summary>
    private static List<FittingPhoto> Thin(IEnumerable<FittingPhoto> fitting)
    {
        List<FittingPhoto> kept = [];
        foreach (var photo in fitting)
        {
            var isNext = kept is [.., var last] && last.IsOfAThing && photo.IsOfAThing && last.Place == photo.Place &&
                         photo.At - last.At < FewSeconds;
            if (!isNext) kept.Add(photo);
            else if (kept[^1].Kept.Found is null && photo.Kept.Found is not null) kept[^1] = photo;
        }

        return kept;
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
