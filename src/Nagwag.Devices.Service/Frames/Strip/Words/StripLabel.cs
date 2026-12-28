using System.Globalization;

namespace Nagwag.Devices.Service.Frames.Strip.Words;

/// <summary>Makes a strip's words for one camera: the photo's own time as the place it hangs in tells it.</summary>
public sealed class StripLabel(TimeZoneInfo zone, bool isPretend)
{
    private const string TimeFormat = "d MMMM yyyy, HH:mm";

    /// <summary>The words for a photo of this moment, such as "24 December 2026, 14:35", always in English.</summary>
    public StripWords WordsFor(DateTimeOffset takenAtUtc)
    {
        var there = TimeZoneInfo.ConvertTime(takenAtUtc, zone);
        return new StripWords(there.ToString(TimeFormat, CultureInfo.InvariantCulture), isPretend);
    }
}
