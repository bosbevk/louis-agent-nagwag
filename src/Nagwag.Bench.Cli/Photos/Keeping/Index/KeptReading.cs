using System.Text.Json.Serialization;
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
    /// <summary>What is kept of this reading.</summary>
    public static KeptReading Of(WatchPhotoRead read, DateTimeOffset at) =>
        new(read.Stage, at, read.Count, read.Explanation);
}
