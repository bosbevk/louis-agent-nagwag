using System.Text.Json.Serialization;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Staying;
using Nagwag.Devices.Contract.Time;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Movements.Recording.Looker;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index;

/// <summary>One kept photo of an event.</summary>
/// <param name="File">What its file is called. Where that lies is never read from here.</param>
/// <param name="TakenAt">When the Eye took it, or when it came where the Eye didn't say, in UTC.</param>
/// <param name="AskedFor">Whether the person asked for it, and not the watch.</param>
/// <param name="Readings">What the watch read in it, in order; none when no reading of it came through.</param>
internal sealed record KeptPhoto(
    string File,
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset TakenAt,
    bool AskedFor,
    IReadOnlyList<KeptReading> Readings)
{
    /// <summary>What was found in it before a model read it; none where nothing looked, or in an older event.</summary>
    public IReadOnlyList<KeptFind>? Found { get; init; }

    /// <summary>
    /// The vehicles the person finder saw, faint ones too, for whoever checks afterwards what bore out a model's word.
    /// A photo is found by those that are sure enough for a box.
    /// </summary>
    public IReadOnlyList<KeptFind>? FoundVehicles { get; init; }

    /// <summary>The other things it was fairly sure of, such as a bag or a knife; none in an older event.</summary>
    public IReadOnlyList<KeptFind>? FoundThings { get; init; }

    /// <summary>The strip under it; none when it has none, and in an older event, which doesn't say.</summary>
    public KeptStrip? Strip { get; init; }

    /// <summary>
    /// What the Looking agent made of people in this photo, alone or with the few it got together: the most it did.
    /// None when it never got this one, or never could tell.
    /// </summary>
    public ModelSaid? Looker { get; init; }

    /// <summary>Whether the Looking agent once answered that it couldn't tell.</summary>
    public bool LookerWasUnsure { get; init; }

    /// <summary>Whether the Looking agent ever saw an animal there.</summary>
    public bool LookerSawAnimal { get; init; }

    /// <summary>Whether it ever saw a vehicle there that did more than stand.</summary>
    public bool LookerSawMovingVehicle { get; init; }

    /// <summary>
    /// Whether the person finder saw something too faint for a box that may be a person; none where it didn't say, and
    /// in an older event.
    /// </summary>
    public bool? FoundFaintPerson { get; init; }

    /// <summary>
    /// Why it stays when only people, animals and moving vehicles are kept; none when nobody judged that yet.
    /// </summary>
    public KeepReason? Stays { get; init; }

    /// <summary>
    /// How many places of it the person finder went through, the whole view among them; none where nothing looked, and
    /// in an older event.
    /// </summary>
    public int? PlacesLooked { get; init; }

    /// <summary>
    /// When it was put away among the empty photos, in UTC, where it is deleted a day later; none while it is here.
    /// </summary>
    [JsonConverter(typeof(UtcTimeConverter))]
    public DateTimeOffset? PutAwayAt { get; init; }

    /// <summary>Whether it was judged and nothing in it keeps it.</summary>
    public bool IsEmpty() => Stays is KeepReason.Nothing;

    /// <summary>This photo with what became known later. An answer that is there already is never made less.</summary>
    public KeptPhoto With(LateNote note)
    {
        var photo = Found is null && note.Found is { } found ? With(found) : this;
        return note.Looker is { } says ? photo.With(says) : photo;
    }

    /// <summary>This photo with what the Looking agent said of it; the same one when that is nothing new.</summary>
    private KeptPhoto With(LookerSays says)
    {
        var isUnsure = says.People is ModelSaid.CannotTell;
        var next = this with
        {
            Looker = isUnsure || Looker >= says.People ? Looker : says.People,
            LookerWasUnsure = LookerWasUnsure || isUnsure,
            LookerSawAnimal = LookerSawAnimal || says.SawAnimal,
            LookerSawMovingVehicle = LookerSawMovingVehicle || says.SawMovingVehicle
        };
        return next == this ? this : next;
    }

    /// <summary>This photo with what was found in it. What these finds say nothing of stays as it was.</summary>
    public KeptPhoto With(FoundInPhoto? found) => this with
    {
        FoundFaintPerson = found?.HasFaintPerson ?? FoundFaintPerson,
        PlacesLooked = found?.PlacesLooked ?? PlacesLooked,
        Found = KeptFind.AllOf(found?.Boxes) ?? Found,
        FoundVehicles = KeptFind.AllOf(found?.Vehicles) ?? FoundVehicles,
        FoundThings = KeptFind.AllOf(found?.Things) ?? FoundThings
    };

    /// <summary>This photo with one reading more, if any, and what was found in it before.</summary>
    public KeptPhoto With(KeptReading? reading, FoundInPhoto? found) => With(found) with
    {
        Readings = reading is null ? Readings : [.. Readings, reading]
    };

    /// <summary>The photo again with these bytes of its file, to show or to draw on.</summary>
    public EyePhoto ToPhoto(byte[] jpeg) => new(jpeg, "")
    {
        TakenAt = TakenAt,
        Strip = Strip?.ToReply(),
        IsKept = true
    };

    /// <summary>
    /// Whether the Looking agent gave its whole answer about it. An older event kept only the words of such an answer.
    /// </summary>
    public bool IsReadInFull() => Readings.Any(reading =>
        reading.Story is not null || reading is { Stage: WatchPhotoStage.Story, Failed: false, Said: not null });

    /// <summary>The most people on it; none when it is not known whether somebody was there.</summary>
    public int? CountPeople()
    {
        var counts = Readings.Where(reading => reading is { Stage: WatchPhotoStage.Story, Failed: false })
            .Select(reading => reading.CountPeople()).ToList();
        var most = Readings.Max(reading => reading.CountPeople());
        // A quick look may see nobody where the whole answer then couldn't tell.
        return most > 0 || (IsReadInFull() && counts.All(count => count is not null)) ? most : null;
    }

    /// <summary>Whether every list in it is whole. The serializer lets a null into one.</summary>
    public bool IsWhole() =>
        (Found ?? []).Concat(FoundVehicles ?? []).Concat(FoundThings ?? []).All(find => find is not null) &&
        Readings.All(reading => reading is not null && reading.IsWhole());
}
