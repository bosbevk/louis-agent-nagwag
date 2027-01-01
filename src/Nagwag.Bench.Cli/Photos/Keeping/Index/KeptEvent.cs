using System.Text.Json;
using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Time;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index;

/// <summary>What stands beside an event's photos: when it began, what noticed it, and what was read on them.</summary>
/// <param name="StartedAt">When it began, in UTC.</param>
/// <param name="NoticedBy">The sensors that noticed it.</param>
/// <param name="LookingModel">The model that read the photos.</param>
/// <param name="ManagerModel">The model that talks with the person.</param>
/// <param name="Photos">The photos, in the order they came in.</param>
internal sealed record KeptEvent(
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset StartedAt,
    NoticingSensors NoticedBy,
    string LookingModel,
    string ManagerModel,
    IReadOnlyList<KeptPhoto> Photos)
{
    /// <summary>The file it stands in.</summary>
    public const string FileName = "what-it-saw.json";

    /// <summary>The file it is written to first, so a write that breaks off never leaves half of one.</summary>
    public const string SavingName = $"{FileName}.saving";

    /// <summary>
    /// The photos that were lost, by their reason. An event kept before these were counted says nothing of them, and
    /// still has to be found to be cleared away.
    /// </summary>
    public IReadOnlyList<PhotoLoss> Lost { get; init; } = [];

    /// <summary>
    /// What the person read about it, in order. None at all for an event of before this was kept, which says nothing
    /// of what else is missing in it either.
    /// </summary>
    public IReadOnlyList<KeptLine>? Told { get; init; }

    /// <summary>
    /// Whether the person wanted only people, cars and animals kept as it began. Without that no photo of it is ever
    /// put away.
    /// </summary>
    public bool KeepsOnlyFinds { get; init; }

    /// <summary>
    /// Windows won't replace a file that somebody reads, however they opened it. So a look at an event and the photo
    /// that comes in meanwhile take turns.
    /// </summary>
    private static readonly Lock Turn = new();

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        WriteIndented = true
    };

    /// <summary>
    /// This event with what became known of photos after they were kept; none when that changes nothing, since a photo
    /// without such a number isn't here and the others have their answer.
    /// </summary>
    /// <param name="notes">What became known, each with the photo's number, from 1.</param>
    public KeptEvent? With(IEnumerable<(int Number, LateNote Note)> notes)
    {
        KeptPhoto[]? photos = null;
        foreach (var (number, note) in notes)
        {
            if ((photos ?? Photos).ElementAtOrDefault(number - 1) is not { } photo) continue;

            var next = photo.With(note);
            if (ReferenceEquals(next, photo)) continue;

            photos ??= [.. Photos];
            photos[number - 1] = next;
        }

        return photos is null ? null : this with { Photos = photos };
    }

    /// <summary>This event with a reading of the photo with this number, from 1; none when that isn't here.</summary>
    /// <param name="number">The photo's number.</param>
    /// <param name="reading">What was read; none when it was only searched for people.</param>
    /// <param name="found">What was found in it before; none when this reading says nothing of that.</param>
    public KeptEvent? With(int number, KeptReading? reading, FoundInPhoto? found)
    {
        if (number < 1 || number > Photos.Count) return null;

        KeptPhoto[] photos = [.. Photos];
        photos[number - 1] = photos[number - 1].With(reading, found);
        return this with { Photos = photos };
    }

    /// <summary>
    /// When the last photo on the strip of this photo was put away as empty; none when one of them stays, or nobody
    /// knows which photos are on it.
    /// </summary>
    /// <param name="newest">The number of the strip's newest photo, from 1.</param>
    public DateTimeOffset? FindStripPutAway(int newest)
    {
        // A later strip of the same photo took the place of the one before.
        var strip = Photos[newest - 1].Readings.LastOrDefault(reading => reading.StripFile is not null);
        var photos = (strip?.StripPhotos ?? []).Select(number => Photos.ElementAtOrDefault(number - 1)).ToList();
        return photos.All(photo => photo is not null && photo.IsEmpty() && photo.PutAwayAt is not null)
            ? photos.Max(photo => photo?.PutAwayAt)
            : null;
    }

    /// <summary>Writes it into this folder.</summary>
    /// <param name="folder">The event's folder.</param>
    /// <param name="isFirst">Whether none stands there yet. When one does after all, this throws.</param>
    public void Write(string folder, bool isFirst)
    {
        var saving = Path.Combine(folder, SavingName);
        using (var file = new FileStream(saving, FileMode.Create, FileAccess.Write, FileShare.Read, bufferSize: 0))
        {
            file.Write(JsonSerializer.SerializeToUtf8Bytes(this, Json));
            // On the disk before it takes the old one's place, or a power cut could leave an empty index.
            file.Flush(flushToDisk: true);
        }

        lock (Turn) File.Move(saving, Path.Combine(folder, FileName), overwrite: !isFirst);
    }

    /// <summary>Whether one lies in this folder, whole or not.</summary>
    public static bool LiesIn(string folder)
    {
        // Even this question can be in the way of a write on Windows.
        lock (Turn) return File.Exists(Path.Combine(folder, FileName));
    }

    /// <summary>The one in this folder; none when what stands there is no whole index of ours.</summary>
    /// <exception cref="IOException">It can't be read now, or isn't there.</exception>
    public static KeptEvent? Read(string folder)
    {
        var index = new FileInfo(Path.Combine(folder, FileName));
        byte[] bytes;
        lock (Turn)
        {
            // We never write a link, so one leads to somebody else's file.
            if (index.LinkTarget is not null) return null;

            bytes = File.ReadAllBytes(index.FullName);
        }

        try
        {
            var read = JsonSerializer.Deserialize<KeptEvent>(bytes, Json);
            // The serializer lets a null into a list, and a person may have changed the file.
            return read is not null && read.Photos.All(photo => photo is not null && photo.IsWhole()) &&
                   read.Lost.All(loss => loss is not null) && (read.Told ?? []).All(line => line is not null)
                ? read
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
