using Nagwag.Devices.Service.Frames.Strip.Words;

namespace Nagwag.Devices.Service.Tests.Frames.Strip.Words;

/// <summary>The strip tells a photo's time as the clock on the wall did, cut to the minute and in English.</summary>
public sealed class StripLabelTests
{
    /// <summary>
    /// The time is the zone's, on the next day too, and the month stays English on a computer set to German.
    /// </summary>
    [TestCase("2026-12-24T12:35:59Z", "24 December 2026, 14:35")]
    [TestCase("2026-12-31T23:05:00Z", "1 January 2027, 01:05")]
    [SetCulture("de-DE")]
    public void TheTime_IsTheZonesInEnglish(string taken, string told)
    {
        var label = new StripLabel(TimeZoneInfo.FindSystemTimeZoneById("Africa/Johannesburg"), isPretend: true);

        Assert.That(label.WordsFor(DateTimeOffset.Parse(taken)), Is.EqualTo(new StripWords(told, true)));
    }

    /// <summary>Where the clocks go forward in summer, the strip's time does too.</summary>
    [TestCase("2026-07-01T12:00:00Z", "1 July 2026, 14:00")]
    [TestCase("2026-12-01T12:00:00Z", "1 December 2026, 13:00")]
    public void TheTime_KnowsSummerTime(string taken, string told)
    {
        var label = new StripLabel(TimeZoneInfo.FindSystemTimeZoneById("Europe/Amsterdam"), isPretend: false);

        Assert.That(label.WordsFor(DateTimeOffset.Parse(taken)), Is.EqualTo(new StripWords(told, false)));
    }
}
