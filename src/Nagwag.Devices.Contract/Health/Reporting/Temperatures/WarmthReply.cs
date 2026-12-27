using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Contract.Health.Reporting.Temperatures;

/// <summary>
/// How warm an Eye is, as it said so at one moment. A number is as old as its own time is before
/// <c>AnsweredAtUtc</c>, whatever the clock of whoever reads it says.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record WarmthReply
{
    /// <summary>
    /// The temperatures as they stood at this answer. Without the Pi's chip, with one thermometer twice, or with a
    /// number read after the answer, it is refused.
    /// </summary>
    public WarmthReply(DateTimeOffset answeredAtUtc, IReadOnlyList<TemperatureReply> temperatures)
    {
        // A reader may hand in a list with an empty place in it. That one is the reader's to find, so it's passed over.
        var thermometers = temperatures.Select(one => one?.Of).ToList();
        if (!thermometers.Contains(Thermometer.PiChip) || thermometers.Distinct().Count() != thermometers.Count)
            throw new ArgumentException(null, nameof(temperatures));

        // A number read after the answer would have an age under nothing.
        if (temperatures.Any(one => one?.ReadAtUtc > answeredAtUtc))
            throw new ArgumentException(null, nameof(temperatures));

        AnsweredAtUtc = answeredAtUtc;
        Temperatures = temperatures;
    }

    /// <summary>The Eye's time of day as it answered.</summary>
    [JsonConverter(typeof(UtcTimeConverter))]
    public DateTimeOffset AnsweredAtUtc { get; }

    /// <summary>The temperature of the Pi's chip, and of anything else the Eye can take.</summary>
    public IReadOnlyList<TemperatureReply> Temperatures { get; }
}
