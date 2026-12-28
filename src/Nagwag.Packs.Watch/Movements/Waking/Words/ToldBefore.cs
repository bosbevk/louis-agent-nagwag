namespace Nagwag.Packs.Watch.Movements.Waking.Words;

/// <summary>What the AI last told the person, and when, in UTC.</summary>
/// <param name="At">When that was.</param>
/// <param name="Said">Its own words.</param>
/// <param name="Doubts">What the program added after them; none when it added nothing.</param>
public sealed record ToldBefore(DateTimeOffset At, string Said, Doubts? Doubts = null);
