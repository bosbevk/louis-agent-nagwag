using Nagwag.Devices.Contract.Ranges;
using Nagwag.Packs.Watch.Movements.Looking;

namespace Nagwag.Packs.Watch.Movements.Waking;

/// <summary>When the AI is woken for what the sensors notice, and what one of its turns may use.</summary>
/// <param name="Looks">How many turns an hour holds.</param>
/// <param name="LookAgainAfter">How long after a visit's first turn the second may come.</param>
/// <param name="ThenEvery">How long after each later turn the next may come.</param>
/// <param name="VisitOverAfter">How long nothing is noticed before whoever comes next is a new visit.</param>
/// <param name="WaitForPerson">The longest a turn waits for a person who is busy in the chat.</param>
/// <param name="TurnTime">The longest one turn may take in all.</param>
/// <param name="ToolCalls">The most tools one turn may call.</param>
/// <param name="TurnDollars">What one turn may cost, in the US dollars the model is paid in.</param>
/// <param name="AnswerLetters">The most letters of its answer that are shown.</param>
/// <param name="PhotosKept">How many offered photos stay in memory while the chat runs, the newest ones.</param>
/// <param name="PhotoBytes">How large those may be together.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record WakeLimits(LookLimits Looks, TimeSpan LookAgainAfter, TimeSpan ThenEvery,
    TimeSpan VisitOverAfter, TimeSpan WaitForPerson, TimeSpan TurnTime, int ToolCalls, decimal TurnDollars,
    int AnswerLetters, int PhotosKept, int PhotoBytes)
{
    /// <summary>
    /// How long one photo may take. No person asked for it, so it keeps to what a photo that opens by itself does, but
    /// it waits for no event of the Eye.
    /// </summary>
    public EventPhotoLimits Photo { get; init; } = EventPhotoLimits.Default;

    /// <summary>
    /// The longest a movement's line may be held while somebody is to look after it. It is no setting: whatever the
    /// others are, the person hears of a movement within this.
    /// </summary>
    public static TimeSpan MostHeld { get; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// The limits a program runs with. A person may make a turn's time, calls and cost smaller, never larger.
    /// </summary>
    public static WakeLimits Default { get; } = new(LookLimits.Default,
        LookAgainAfter: TimeSpan.FromMinutes(2),
        ThenEvery: TimeSpan.FromMinutes(5),
        VisitOverAfter: TimeSpan.FromMinutes(10),
        WaitForPerson: TimeSpan.FromMinutes(5),
        TurnTime: TimeSpan.FromMinutes(1),
        ToolCalls: 6,
        TurnDollars: 0.02m,
        AnswerLetters: 240,
        PhotosKept: 50,
        PhotoBytes: 128 * 1024 * 1024);

    /// <summary>The bounds of the wait before a visit's second turn.</summary>
    public static AllowedRange<TimeSpan> LookAgainAfterRange { get; } =
        new(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(10));

    /// <summary>The bounds of the wait before each later one.</summary>
    public static AllowedRange<TimeSpan> ThenEveryRange { get; } =
        new(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(30));

    /// <summary>Shorter, and who sits still is many visits; longer, and the next person is no new one.</summary>
    public static AllowedRange<TimeSpan> VisitOverAfterRange { get; } =
        new(TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(30));

    /// <summary>The bounds of the wait for a person who is busy.</summary>
    public static AllowedRange<TimeSpan> WaitForPersonRange { get; } =
        new(TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(10));

    /// <summary>Shorter, and a photo that is read in the usual time comes too late.</summary>
    public static AllowedRange<TimeSpan> TurnTimeRange { get; } =
        new(TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(1));

    /// <summary>With fewer than two it can't look and end its turn.</summary>
    public static AllowedRange<int> ToolCallsRange { get; } = new(2, 6);

    /// <summary>The bounds of what one turn may cost.</summary>
    public static AllowedRange<decimal> TurnDollarsRange { get; } = new(0.005m, 0.02m);

    /// <summary>The bounds of how much of an answer is shown.</summary>
    public static AllowedRange<int> AnswerLettersRange { get; } = new(80, 240);

    /// <summary>The bounds of how many photos are kept: the last one, up to a whole night of them.</summary>
    public static AllowedRange<int> PhotosKeptRange { get; } = new(1, 200);

    /// <summary>The bounds of their size together, from a few large photos to half a gigabyte.</summary>
    public static AllowedRange<int> PhotoBytesRange { get; } = new(16 * 1024 * 1024, 512 * 1024 * 1024);
}
