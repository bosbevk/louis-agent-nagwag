using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index;

/// <summary>One line the person read about the event.</summary>
/// <param name="At">The time they read with it, in UTC.</param>
/// <param name="Said">Its words.</param>
/// <param name="InFull">All that was seen, when those words are only a part of it.</param>
/// <param name="Photo">The number of the photo it speaks of, from 1; none when it has none.</param>
internal sealed record KeptLine(
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset At,
    string Said,
    string? InFull,
    int? Photo)
{
    /// <summary>Whether the person never read it, since they knew of something newer by then.</summary>
    public bool IsAside { get; init; }
}
