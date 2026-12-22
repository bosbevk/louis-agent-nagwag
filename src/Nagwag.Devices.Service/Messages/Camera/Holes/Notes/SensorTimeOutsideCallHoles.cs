using System.Globalization;

namespace Nagwag.Devices.Service.Messages.Camera.Holes.Notes;

/// <summary>A sensor time that fell outside its picture's call: that time, in UTC as ISO 8601.</summary>
public sealed record SensorTimeOutsideCallHoles(string SensorTimeUtc)
{
    /// <summary>
    /// ISO 8601 in UTC to the millisecond, since a sensor time can miss its call by less than a second.
    /// </summary>
    private const string Iso8601Utc = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    /// <summary>The holes of this sensor time.</summary>
    public static SensorTimeOutsideCallHoles Of(DateTimeOffset sensorTime) =>
        new(sensorTime.UtcDateTime.ToString(Iso8601Utc, CultureInfo.InvariantCulture));
}
