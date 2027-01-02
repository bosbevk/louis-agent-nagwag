namespace Nagwag.Packs.Watch.Movements.Story.Room.Members.Fixed;

/// <summary>A fixed thing that was read as shut and then as open, or the other way round.</summary>
/// <param name="At">When the photo was taken that first showed it so, in UTC.</param>
/// <param name="Name">What it is called, such as "metal gate".</param>
/// <param name="Now">How it stands since.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record StandingTurn(DateTimeOffset At, string Name, Standing Now);
