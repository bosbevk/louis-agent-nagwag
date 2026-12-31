using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Watching;

/// <summary>
/// What the pictures of one opening came to: how many, how far apart, how heavy, how warm the camera got and when its
/// light had settled. It keeps no picture.
/// </summary>
internal sealed class PictureTally(TimeProvider clock)
{
    private readonly Lock _gate = new();
    private readonly long _began = clock.GetTimestamp();
    private readonly SortedDictionary<int, TimeSpan> _reached = [];
    private Sums _sums = new();
    private long? _lastCame;

    /// <summary>The camera's temperatures, in °C, whose first moment is kept.</summary>
    public static IReadOnlyList<int> Marks { get; } = [45, 47, 48];

    /// <summary>What it all came to so far.</summary>
    public Sums SoFar
    {
        get
        {
            lock (_gate)
                return _sums;
        }
    }

    /// <summary>How long after the opening began the camera first was this warm, or none when it never was.</summary>
    public TimeSpan? WhenItReached(int mark)
    {
        lock (_gate)
            return _reached.TryGetValue(mark, out var when) ? when : null;
    }

    /// <summary>Counts a picture that has just come.</summary>
    public void Take(FeedPicture picture)
    {
        lock (_gate)
        {
            long now = clock.GetTimestamp();
            var since = clock.GetElapsedTime(_began, now);
            var gap = _lastCame is { } last ? clock.GetElapsedTime(last, now) : TimeSpan.Zero;
            _lastCame = now;

            _sums = _sums.With(picture, since, gap);
            foreach (int mark in Marks.Where(mark => picture.SensorCelsius >= mark)) _reached.TryAdd(mark, since);
        }
    }

    /// <summary>The numbers themselves, at one moment.</summary>
    internal sealed record Sums
    {
        /// <summary>How many pictures came.</summary>
        public int Pictures { get; private init; }

        /// <summary>The longest time between two of them.</summary>
        public TimeSpan LongestGap { get; private init; }

        /// <summary>How much the lightest weighed, in bytes, or none before the first.</summary>
        public int? Lightest { get; private init; }

        /// <summary>How much the heaviest weighed.</summary>
        public int Heaviest { get; private init; }

        /// <summary>How much they weighed together.</summary>
        public long Bytes { get; private init; }

        /// <summary>How warm the camera said it was with the last one that said so.</summary>
        public double? Celsius { get; private init; }

        /// <summary>How long the first one took to come, from the moment the opening began.</summary>
        public TimeSpan? FirstAfter { get; private init; }

        /// <summary>How long after the opening began the last one came.</summary>
        public TimeSpan LastAfter { get; private init; }

        /// <summary>How long it took until the camera said that it had settled on the light.</summary>
        public TimeSpan? SettledAfter { get; private init; }

        /// <summary>These with one more picture, this long after the opening and the one before it.</summary>
        public Sums With(FeedPicture picture, TimeSpan since, TimeSpan gap) => new()
        {
            Pictures = Pictures + 1,
            LongestGap = gap > LongestGap ? gap : LongestGap,
            Lightest = Math.Min(Lightest ?? int.MaxValue, picture.Jpeg.Length),
            Heaviest = Math.Max(Heaviest, picture.Jpeg.Length),
            Bytes = Bytes + picture.Jpeg.Length,
            Celsius = picture.SensorCelsius ?? Celsius,
            FirstAfter = FirstAfter ?? since,
            LastAfter = since,
            SettledAfter = SettledAfter ?? (picture.HasLightSettled ? since : null)
        };
    }
}
