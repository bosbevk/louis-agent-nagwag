namespace Nagwag.Packs.Watch.Telling;

/// <summary>How often the chat may speak first, and how long it gathers the rest.</summary>
/// <param name="Stock">The most lines each sensor may have in hand.</param>
/// <param name="LineGap">How long before the same sensor may have another line.</param>
/// <param name="Refill">How long without a sighting gives that sensor one line back.</param>
/// <param name="FreshAfter">How long without a subject lets it start afresh.</param>
/// <param name="GatherAfter">How long the oldest waiting news can wait for company.</param>
/// <param name="Hour">How long makes a run of the same, and how often the chat then tells it.</param>
public sealed record LineLimits(int Stock, TimeSpan LineGap, TimeSpan Refill, TimeSpan FreshAfter,
    TimeSpan GatherAfter, TimeSpan Hour);
