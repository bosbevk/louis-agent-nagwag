using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Waking.Signs;

/// <summary>
/// A short line that says the watching goes on. The program writes it from a look's reading, with no model call. It
/// offers no photo, and it is no news for the AI the person talks to.
/// </summary>
/// <param name="Kind">Which line it is.</param>
/// <param name="At">The time the person reads it with, in UTC.</param>
/// <param name="PhotoAt">When the photo it goes by was taken.</param>
/// <param name="People">How many people that photo shows.</param>
/// <param name="Who">Everybody in it, when all of them have a number; none otherwise.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record SignOfLife(SignKind Kind, DateTimeOffset At, DateTimeOffset PhotoAt, PeopleSeen People,
    IReadOnlyList<PersonInSight> Who)
{
    /// <summary>
    /// Where each thing that is still open was last seen, in the program's own sentences; empty when there is none. It
    /// ends the line, so a quiet place never sounds like the end of it.
    /// </summary>
    public string StillOpen { get; init; } = "";
}
