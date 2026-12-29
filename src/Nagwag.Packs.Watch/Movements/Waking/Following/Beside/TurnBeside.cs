using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Waking.Words;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Beside;

/// <summary>The turn that the looks beside it belong to.</summary>
/// <param name="Story">What reads the photos and remembers the visit.</param>
/// <param name="MovementAt">When the movement began that the turn is for.</param>
/// <param name="Moved">All that moved until the turn began.</param>
/// <param name="Cost">What the turn itself costs, which the day's brake doesn't know of until it ends.</param>
/// <param name="TellerOf">Makes what tells the person of one look.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record TurnBeside(StoryLook Story, DateTimeOffset MovementAt, IReadOnlyList<Moved> Moved,
    ITurnCost Cost, Func<FollowedLook, StepTeller> TellerOf);
