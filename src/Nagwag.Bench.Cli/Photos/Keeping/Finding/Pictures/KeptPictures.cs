using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Telling;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Bench.Cli.Photos.Keeping.Finding.Pictures;

/// <summary>
/// Finds photos in the events on the disk by what was read on them, those of an earlier start too. It reads only
/// files with our own names in folders with our own names, and writes none itself.
/// </summary>
/// <param name="root">The folder of all events.</param>
/// <param name="clock">The person's zone, which every time is told in.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal sealed class KeptPictures(string root, TimeProvider clock) : IKeptPictures
{
    /// <summary>The most people, things and steps that are told of one photo.</summary>
    private const int MostTold = 3;

    /// <summary>The largest file that is read, which is the largest photo a camera's settings allow.</summary>
    private const long MostBytes = 8 * 1024 * 1024;

    /// <summary>Gets what was found on a photo of this event after it was kept, to write it there.</summary>
    public Action<EventPlace, int, LateNote>? KeepNote { get; init; }

    /// <inheritdoc />
    public FoundPhoto NoteFound(FoundPhoto photo, FoundInPhoto found)
    {
        var place = EventPlace.Try(() => EventPlace.ListIn(root))?.FirstOrDefault(one =>
            one.Name.Tell() == photo.Event);
        var note = new LateNote(found, Looker: null);
        if (place?.ReadIndex()?.With([(photo.Number, note)]) is not { } kept) return photo;

        KeepNote?.Invoke(place, photo.Number, note);
        return photo with { Sight = KeptSights.Of(kept.Photos[photo.Number - 1]) };
    }

    /// <inheritdoc />
    public FoundPhotos Find(PhotoSearch search, CancellationToken cancellationToken)
    {
        if (EventPlace.Try(() => EventPlace.ListIn(root)) is not { } places)
            return new FoundPhotos(EventLookUp.CantBeRead, []);
        if (search.Event.Length > 0)
        {
            // The name is only held against those that are there, and never becomes a path.
            places = [.. places.Where(place => place.Name.Tell() == search.Event)];
            if (places.Count == 0) return new FoundPhotos(EventLookUp.NoSuchEvent, []);
        }

        List<FittingPhoto> fitting = [];
        List<PhotoLoss> losses = [];
        var (notRead, unreadable) = (0, 0);
        foreach (var place in places)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (place.ReadIndex() is not { } kept)
            {
                // How long it went on isn't known then, only when it began.
                if (search.What.Covers(place.Name.Began, place.Name.Began)) unreadable++;
                continue;
            }

            var (fits, unread) = Look(place, kept, search);
            fitting.AddRange(fits);
            notRead += unread;
            // One that was asked for by its number is there or isn't, whatever else was lost.
            if (search.Number == 0) losses.AddRange(kept.Lost.Where(loss => Covers(search, loss.At)));
        }

        var pick = search.What.Moment is { } moment ? PhotoPick.Near(fitting, moment) : PhotoPick.Of(fitting);
        FoundPhoto[] read = [.. pick.Photos.Select(TryRead).OfType<FoundPhoto>()];
        return new FoundPhotos(EventLookUp.Read, read)
        {
            More = fitting.Count - pick.Photos.Count,
            MoreMoments = pick.MoreMoments,
            NotRead = notRead,
            Lost = losses.Count == 0 ? null : (int)Math.Min(losses.Sum(loss => loss.Photos), int.MaxValue),
            Unreadable = unreadable + pick.Photos.Count - read.Length
        };
    }

    /// <summary>The photos of one event that fit, and how many nobody can tell of, since they weren't read.</summary>
    private (IReadOnlyList<FittingPhoto> Fits, int NotRead) Look(EventPlace place, KeptEvent kept, PhotoSearch search)
    {
        List<FittingPhoto> fits = [];
        var notRead = 0;
        var visitors = new KeptVisitors(kept, search.What, search.OnlySure);
        foreach (var (at, photo) in kept.Photos.Index())
        {
            var number = at + 1;
            if (search.Number != 0 && search.Number != number || !Covers(search, photo.TakenAt)) continue;
            // Nothing is on one that was put away, and its picture isn't here to show.
            if (photo.PutAwayAt is not null) continue;

            string[] read =
                [.. EventWords.ListPieces(photo, search.OnlySure).Except(FoundThings.ListMadeUp(photo)).Where(Fits)];
            string[] things = search.What.Words.Count == 0 ? [] : [.. FoundThings.ListOn(photo).Where(Fits)];
            // Where the model's own words fit already, the finder's would only say the same again.
            var found = read.Length > 0 ? [] : things;
            string[] pieces = [.. read.Concat(found).Concat(visitors.ListOn(photo)).Distinct().Take(MostTold)];
            if (pieces.Length > 0 || search.What.Words.Count == 0)
            {
                // One photo can't tell a parked car from one that drives.
                var told = string.Join("; ", pieces.Select(ParkedCars.TakeOut));
                fits.Add(new FittingPhoto(place, number, ToLocal(photo.TakenAt), photo, told)
                {
                    IsOfAThing = things.Length > 0
                });
            }
            else if (!photo.IsReadInFull()) notRead++;
        }

        return (fits, notRead);

        bool Fits(string piece) => search.What.Words.Count == 0 || search.What.Fits(piece);
    }

    private bool Covers(PhotoSearch search, DateTimeOffset at) => search.What.Covers(ToLocal(at), ToLocal(at));

    private DateTime ToLocal(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, clock.LocalTimeZone).DateTime;

    /// <summary>This one with its picture; none when its file is gone, is a link or can't be read now.</summary>
    private static FoundPhoto? TryRead(FittingPhoto photo)
    {
        if (EventPlace.Try(() => ReadFile(photo)) is not { } jpeg) return null;

        var picture = photo.Kept.ToPhoto(jpeg);
        var at = EventWords.TellTime(photo.At);
        return new FoundPhoto(photo.Place.Name.Tell(), photo.Number, at, photo.Words, picture,
            KeptSights.Of(photo.Kept));
    }

    /// <summary>
    /// The photo's bytes. Its name is worked out from its number and never taken from the index, which somebody may
    /// have changed.
    /// </summary>
    private static byte[]? ReadFile(FittingPhoto photo)
    {
        if (photo.Place.Paths is not { } paths) return null;

        var file = new FileInfo(paths.Photo(photo.Number));
        var isOurs = file is { Exists: true, LinkTarget: null, Length: <= MostBytes };
        return isOurs ? File.ReadAllBytes(file.FullName) : null;
    }
}
