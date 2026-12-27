using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Nights;

/// <summary>
/// A night made from its number alone, so the same number is the same night in every run: people who come close
/// together or far apart while anything goes wrong, or visitors at the door.
/// </summary>
internal static class RandomNight
{
    /// <summary>How far off somebody at the door is, in metres.</summary>
    private const double AtTheDoor = 2;

    /// <summary>How far off somebody in view is who isn't at the door, in metres.</summary>
    private const double InView = 4;

    /// <summary>
    /// Every reading, half a second apart, of ten to twenty minutes in which people come close together or far apart,
    /// and the sensors, the camera and the clock go wrong at any moment.
    /// </summary>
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
            var metres = isThere[at] ? InView : 0;
            var radar = radarBroken[at] || isUnread[at] ? null : new RadarReading(isThere[at], metres);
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
    /// Every reading, half a second apart, of an hour in which only the motion sensor works and nothing goes wrong.
    /// Most movements are short, and the next comes within a minute or after some minutes.
    /// </summary>
    public static IReadOnlyList<NightReading> ReadingsWithMotionAloneOf(int number)
    {
        var random = new Random(number);
        const int length = 7200;

        // Now and then somebody goes on moving for up to five minutes.
        var passes = Stretches(random, length, longestStay: 10, longestGap: 120, farGap: 600);
        var lingers = Stretches(random, length, longestStay: 600, longestGap: 1800, farGap: 6000);
        return
        [
            .. passes.Zip(lingers, (isPassing, isLingering) => new NightReading(
                new PresenceReply(null, new HeatReading(isPassing || isLingering), [], [], []),
                HasFailed: false, TimeSpan.Zero))
        ];
    }

    /// <summary>
    /// Every reading, half a second apart, of ten minutes of visitors: two in three stand at the door for a while and
    /// step back from it, and most are followed within twelve seconds. One night in three the camera can fail.
    /// </summary>
    public static IReadOnlyList<NightReading> ReadingsAtTheDoorOf(int number)
    {
        var random = new Random(number);
        var metres = new double[1200];
        var at = random.Next(60);
        while (at < metres.Length)
        {
            // A visitor is at the door until here, or never, and in view for a while after it.
            var closeUntil = random.Next(3) > 0 ? at + 4 + random.Next(60) : at;
            var end = closeUntil + 4 + random.Next(40);
            for (var there = at; there < Math.Min(end, metres.Length); there++)
                metres[there] = there < closeUntil || metres[there] is AtTheDoor ? AtTheDoor : InView;

            // The next may come while this one is still there, or only after some minutes.
            at = random.Next(4) > 0 ? Math.Max(0, end - 10 + random.Next(34)) : end + 60 + random.Next(300);
        }

        var cameraBroken = random.Next(3) == 0
            ? Stretches(random, metres.Length, longestStay: 300, longestGap: 200, farGap: 900)
            : new bool[metres.Length];
        return
        [
            .. metres.Zip(cameraBroken, (away, hasFailed) => new NightReading(
                new PresenceReply(new RadarReading(away > 0, away), new HeatReading(away > 0), [], [], []),
                hasFailed, TimeSpan.Zero))
        ];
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
