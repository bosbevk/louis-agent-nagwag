namespace Nagwag.Bench.Cli.Tests.Photos.Keeping;

/// <summary>A clock that stands still, in a place two hours ahead of UTC.</summary>
internal sealed class TwoHoursAhead(DateTimeOffset now) : TimeProvider
{
    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone { get; } =
        TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "two-ahead", "two-ahead");

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => now;
}
