namespace Nagwag.Packs.Watch.Movements.Waking.Words;

/// <summary>What the AI last told the person, and when, in UTC.</summary>
public sealed record ToldBefore(DateTimeOffset At, string Said);
