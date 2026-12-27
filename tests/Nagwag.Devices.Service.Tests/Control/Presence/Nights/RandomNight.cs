using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Nights;

/// <summary>
/// A night made from its number alone, so the same number is the same night in every run: ten to twenty minutes in
/// which people come close together or far apart, and the sensors, the camera and the clock go wrong at any moment.
/// </summary>
internal static class RandomNight
{
    /// <summary>Every reading of this night, half a second apart.</summary>
    public static IReadOnlyList<NightReading> ReadingsOf(int number)
    {
        var random = new Random(number);
        var length = 1200 + random.Next(1200);

        // Most people stay up to half a minute, and the next comes at once, soon, or after some minutes. Now and then
        // somebody stays for up to five.
        var passes = Stretches(random, length, longestStay: 60, longestGap: 60, farGap: 500);
        var lingers = Stretches(random, length, longestStay: 600, longestGap: 1200, farGap: 3000);
        bool[] isThere = [.. passes.Zip(lingers, (isPassing, isLingering) => isPassing || isLingering)];

        // Whoever stands still is there for the radar alone.
        var standsStill = Stretches(random, length, longestStay: 40, longestGap: 60, farGap: 300);
        var radarBroken = Stretches(random, length, longestStay: 600, longestGap: 200, farGap: 1500);
        var motionBroken = Stretches(random, length, longestStay: 300, longestGap: 200, farGap: 1500);
        var cameraBroken = Stretches(random, length, longestStay: 900, longestGap: 200, farGap: 900);
        var isUnread = Stretches(random, length, longestStay: 6, longestGap: 400, farGap: 2000);

        // One night in three has a clock that is set back now and then, by a second or by an hour.
        var isSetBack = random.Next(3) == 0;
        var readings = new List<NightReading>(length);
        for (var at = 0; at < length; at++)
        {
            var radar = radarBroken[at] || isUnread[at] ? null : new RadarReading(isThere[at], isThere[at] ? 4 : 0);
            var motion = motionBroken[at] || isUnread[at] ? null : new HeatReading(isThere[at] && !standsStill[at]);
            var hasFailed = cameraBroken[at] || (radarBroken[at] && motionBroken[at]);
            var setBack = isSetBack && random.Next(400) == 0
                ? TimeSpan.FromSeconds(random.Next(2) == 0 ? 1 : 3600)
                : TimeSpan.Zero;
            readings.Add(new NightReading(new PresenceReply(radar, motion, [], [], []), hasFailed, setBack));
        }

        return readings;
    }

    /// <summary>
    /// When something holds, reading by reading: stretches of at most this many readings, with a short gap between two
    /// of them or, one time in four, one that may be far longer.
    /// </summary>
    private static bool[] Stretches(Random random, int length, int longestStay, int longestGap, int farGap)
    {
        var holds = new bool[length];
        var at = random.Next(farGap);
        while (at < length)
        {
            var end = Math.Min(length, at + 1 + random.Next(longestStay));
            Array.Fill(holds, true, at, end - at);
            at = end + 1 + random.Next(random.Next(4) == 0 ? farGap : longestGap);
        }

        return holds;
    }
}
