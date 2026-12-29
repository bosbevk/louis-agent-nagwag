using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Packs.Watch.Telling;

/// <summary>How often the chat may speak first, and how long it gathers the rest.</summary>
/// <param name="Stock">The most lines each sensor may have in hand.</param>
/// <param name="LineGap">How long before the same sensor may have another line.</param>
/// <param name="Refill">How long without a sighting gives that sensor one line back.</param>
/// <param name="FreshAfter">How long without a subject lets it start afresh.</param>
/// <param name="GatherAfter">How long the oldest waiting news can wait for company.</param>
/// <param name="Hour">How long makes a run of the same, and how often the chat then tells it.</param>
public sealed record LineLimits(int Stock, TimeSpan LineGap, TimeSpan Refill, TimeSpan FreshAfter,
    TimeSpan GatherAfter, TimeSpan Hour)
{
    /// <summary>The limits a chat keeps to unless a person chose others.</summary>
    public static LineLimits Default { get; } = new(Stock: 12, LineGap: TimeSpan.FromSeconds(10),
        Refill: TimeSpan.FromMinutes(10), FreshAfter: TimeSpan.FromMinutes(10), GatherAfter: TimeSpan.FromMinutes(10),
        Hour: TimeSpan.FromHours(1));

    /// <summary>
    /// How long an Eye has to be back until its next absence has a line at both ends again. One that comes and goes
    /// faster would fill the screen, and is counted.
    /// </summary>
    public static TimeSpan EyeFreshAfter { get; } = TimeSpan.FromMinutes(2);

    /// <summary>With fewer than one no movement had a line; with many more a loose cable fills the screen.</summary>
    public static AllowedRange<int> StockRange { get; } = new(1, 30);

    /// <summary>Shorter, and one sensor could fill the screen; longer, and a second visitor is only counted.</summary>
    public static AllowedRange<TimeSpan> LineGapRange { get; } = new(TimeSpan.FromSeconds(5), TimeSpan.FromMinutes(1));

    /// <summary>A person never hears of something later than the ten minutes the default gives.</summary>
    public static AllowedRange<TimeSpan> GatherAfterRange { get; } =
        new(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(10));

    /// <summary>What goes on all night is never told less often than the hour the default gives.</summary>
    public static AllowedRange<TimeSpan> HourRange { get; } = new(TimeSpan.FromMinutes(10), TimeSpan.FromHours(1));
}
