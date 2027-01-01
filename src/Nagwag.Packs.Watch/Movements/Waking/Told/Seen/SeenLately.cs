namespace Nagwag.Packs.Watch.Movements.Waking.Told.Seen;

/// <summary>Who the newest photos show, in the program's own sentences, for a question about now.</summary>
/// <param name="Now">Who the newest one shows, when that is only seconds old; empty else.</param>
/// <param name="Before">Who was there last, and when, once the newest one is without them; empty else.</param>
/// <param name="IsGone">Whether more than one photo since then is without them.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record SeenLately(string Now, string Before, bool IsGone)
{
    /// <summary>Nobody, or no such photo.</summary>
    public static SeenLately Nobody { get; } = new("", "", IsGone: false);
}
