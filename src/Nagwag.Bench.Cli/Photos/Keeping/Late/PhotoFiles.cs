using System.Runtime.CompilerServices;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Bench.Cli.Photos.Keeping.Late;

/// <summary>
/// Where each photo went that was handed over, and what became known of those that wait to have that written beside
/// them. That may come before the photo is on the disk, or long after its event.
/// </summary>
internal sealed class PhotoFiles
{
    private readonly Lock _gate = new();

    /// <summary>By the photo itself, for as long as anybody holds a copy of it. It holds on to none.</summary>
    private readonly ConditionalWeakTable<object, Place> _places = [];

    private List<(Place Place, LateNote Note)> _waiting = [];

    /// <summary>This photo was handed over and will be written.</summary>
    public void Expect(EyePhoto photo) => _places.AddOrUpdate(photo.Identity, new Place());

    /// <summary>This photo is on the disk, in this file.</summary>
    public void NoteWritten(EyePhoto photo, PhotoFile file)
    {
        if (_places.TryGetValue(photo.Identity, out var place))
            lock (_gate) place.Written = file;
    }

    /// <summary>This photo never gets to the disk, and nothing that was found on it either.</summary>
    public void NoteLost(EyePhoto photo)
    {
        if (!_places.TryGetValue(photo.Identity, out var place)) return;

        _places.Remove(photo.Identity);
        lock (_gate) _waiting.RemoveAll(one => one.Place == place);
    }

    /// <summary>The photo's file, for any copy of it; none while it isn't there.</summary>
    public PhotoFile? Find(EyePhoto photo)
    {
        if (!_places.TryGetValue(photo.Identity, out var place)) return null;

        lock (_gate) return place.Written;
    }

    /// <summary>The numbers of these photos in this event; none when one of them isn't on the disk there.</summary>
    public IReadOnlyList<int>? FindNumbers(string folder, IEnumerable<EyePhoto> photos)
    {
        var files = photos.Select(Find).ToList();
        return files.All(file => file?.Folder == folder)
            ? [.. files.OfType<PhotoFile>().Select(file => file.Number)]
            : null;
    }

    /// <summary>This became known of that photo. Of one that isn't kept it is let go.</summary>
    public void Add(EyePhoto photo, LateNote note)
    {
        if (!_places.TryGetValue(photo.Identity, out var place)) return;

        lock (_gate) _waiting.Add((place, note));
    }

    /// <summary>Takes out all notes whose photos are on the disk by now, by their folder.</summary>
    public IReadOnlyList<IGrouping<string, (int Number, LateNote Note)>> TakeReady()
    {
        lock (_gate)
        {
            if (_waiting.Count == 0) return [];

            var ready = _waiting.ToLookup(one => one.Place.Written is not null);
            _waiting = [.. ready[false]];
            return
            [
                .. ready[true].GroupBy(one => one.Place.Written!.Folder,
                    one => (one.Place.Written!.Number, one.Note))
            ];
        }
    }

    /// <summary>These couldn't be written now, and are tried again with what comes next.</summary>
    public void PutBack(IGrouping<string, (int Number, LateNote Note)> notes)
    {
        lock (_gate)
            _waiting.AddRange(notes.Select(one =>
                (new Place { Written = new PhotoFile(notes.Key, one.Number) }, one.Note)));
    }

    /// <summary>Where one photo is, once it is written. Two are never the same.</summary>
    private sealed class Place
    {
        public PhotoFile? Written { get; set; }
    }
}
