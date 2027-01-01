using System.Text.Json.Serialization;
using LouisAgent.Choices;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen.Looks;
using Nagwag.Devices.Contract.Time;
using Nagwag.Packs.Watch.Movements.Recording;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index;

/// <summary>One thing the Looking agent read in a kept photo.</summary>
/// <param name="Stage">Which kind of reading it was.</param>
/// <param name="At">When it came, in UTC.</param>
/// <param name="People">How many people it counted; none when it didn't say.</param>
/// <param name="Said">Its words; none when it gave none.</param>
internal sealed record KeptReading(
    WatchPhotoStage Stage,
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset At,
    int? People,
    string? Said)
{
    /// <summary>Its whole answer about the photo; none for another kind of reading, or in an older event.</summary>
    public KeptStory? Story { get; init; }

    /// <summary>What happened over the last few photos; none likewise, and when it couldn't tell.</summary>
    public IReadOnlyList<KeptStep>? Steps { get; init; }

    /// <summary>How whoever those photos showed looked; none likewise.</summary>
    public IReadOnlyList<KeptLooks>? Looks { get; init; }

    /// <summary>
    /// What the film strip it was given is called; none when it got its photos one by one, or in an older event. The
    /// file is missing when there was no room for it, or the photos needed that room later.
    /// </summary>
    public string? StripFile { get; init; }

    /// <summary>
    /// The numbers of the photos on that strip; none when one of them isn't in this event, or in an older event, which
    /// doesn't say.
    /// </summary>
    public IReadOnlyList<int>? StripPhotos { get; init; }

    /// <summary>Whether the reading failed, so nobody knows what it would have said.</summary>
    public bool Failed { get; init; }

    /// <summary>What is kept of this reading.</summary>
    public static KeptReading Of(WatchPhotoRead read, DateTimeOffset at)
    {
        var steps = KeptStep.AllOf(read);
        // With the steps kept, its words are only what was going on in the newest photo.
        var said = steps is null ? read.Explanation : read.Action?.Answer?.Now;
        return new KeptReading(read.Stage, at, read.Count, said)
        {
            Story = KeptStory.Of(read),
            Steps = steps,
            Looks = KeptLooks.AllOf(read),
            Failed = read.Action?.Failure is not null
        };
    }

    /// <summary>This reading with the strip it was given.</summary>
    /// <param name="file">What the strip is called.</param>
    /// <param name="photos">The numbers of the photos on it; none when one isn't in this event.</param>
    public KeptReading WithStrip(string file, IReadOnlyList<int>? photos) => this with
    {
        StripFile = file,
        StripPhotos = photos
    };

    /// <summary>Whether every list in it is whole. The serializer lets a null into one.</summary>
    public bool IsWhole() => (Steps ?? []).All(step => step is not null) &&
                             (Looks ?? []).All(looks => looks is not null) &&
                             (Story?.Persons ?? []).All(person => person is not null) &&
                             (Story?.Others ?? []).All(other => other is not null);

    /// <summary>
    /// The most people it saw. Nobody seen is only a count when it could count and nothing may have been missed; else
    /// there is none.
    /// </summary>
    public int? CountPeople() => Math.Max(People ?? 0, Story?.Persons.Count ?? 0) switch
    {
        > 0 and var seen => seen,
        _ when Story is { MayBeMore: true } => null,
        _ => People
    };
}
