using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Contract.Kept;

/// <summary>What a program is told of one photo the Eye took for a watch, beside the photo itself.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record KeptFacts
{
    /// <summary>The facts of one photo. One of no bytes is refused, and so is a movement numbered under 1.</summary>
    public KeptFacts(KeptNumber number, DateTimeOffset takenAtUtc, long bytes, MeasurementReply cameraCelsius,
        long? movement, bool isLightSettled, StripReply strip)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(bytes, 1);
        if (movement is < 1)
            throw new ArgumentOutOfRangeException(nameof(movement));

        Number = number;
        TakenAtUtc = takenAtUtc;
        Bytes = bytes;
        CameraCelsius = cameraCelsius;
        Movement = movement;
        IsLightSettled = isLightSettled;
        Strip = strip;
    }

    /// <summary>Its number.</summary>
    public KeptNumber Number { get; }

    /// <summary>The moment the camera took it, by the Eye's time of day, and never when it was read.</summary>
    [JsonConverter(typeof(UtcTimeConverter))]
    public DateTimeOffset TakenAtUtc { get; }

    /// <summary>How large the photo is as it is handed over, its strip included.</summary>
    public long Bytes { get; }

    /// <summary>How warm the camera was, in °C, or not measured, which never means cool.</summary>
    public MeasurementReply CameraCelsius { get; }

    /// <summary>
    /// The number of the movement it belongs to, counted within its start, or none when none was known.
    /// </summary>
    public long? Movement { get; }

    /// <summary>Whether the camera had settled on the light. If not, the photo may be too dark or too bright.</summary>
    public bool IsLightSettled { get; }

    /// <summary>The strip under it, so nobody takes its rows for what the camera saw.</summary>
    public StripReply Strip { get; }
}
