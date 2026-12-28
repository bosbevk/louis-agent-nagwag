using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Packs.Watch.Tests.Photos;

/// <summary>The person's own time in an Eye's words.</summary>
public sealed class LocalTimesTests
{
    /// <summary>Each time in UTC becomes theirs, with its date when that isn't today; nothing else changes.</summary>
    [TestCase("Taken at 2026-12-24T20:15:00Z, facing pan 0.", "Taken at 22:15, facing pan 0.")]
    [TestCase("Taken at 2026-12-23T20:15:00Z.", "Taken at 23 December 22:15.")]
    [TestCase("Taken at 2026-12-24T23:30:00Z.", "Taken at 25 December 01:30.")]
    [TestCase("No time here.", "No time here.")]
    public void ATimeInUtc_BecomesTheirOwn(string said, string expected)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 24, 21, 0, 0, TimeSpan.Zero));
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("two east", TimeSpan.FromHours(2), null, null));

        Assert.That(LocalTimes.Ready(said, clock), Is.EqualTo(expected));
    }
}
