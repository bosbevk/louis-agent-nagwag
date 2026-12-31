using System.Text.Json.Serialization;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index;

/// <summary>One kept photo of an event.</summary>
/// <param name="File">Its file, beside the index.</param>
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

    /// <summary>Whether every list in it is whole. The serializer lets a null into one.</summary>
    public bool IsWhole() => (Found ?? []).All(find => find is not null) &&
                             Readings.All(reading => reading is not null && reading.IsWhole());
}
