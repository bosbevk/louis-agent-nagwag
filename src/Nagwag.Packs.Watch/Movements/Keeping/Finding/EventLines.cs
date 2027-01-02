namespace Nagwag.Packs.Watch.Movements.Keeping.Finding;

/// <summary>What looking something up in the kept events gives.</summary>
/// <param name="How">How that went.</param>
/// <param name="Lines">The answer. A model's words are in it, so it is text from outside.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record EventLines(EventLookUp How, IReadOnlyList<string> Lines)
{
    /// <summary>How many events couldn't be read, and may fit too.</summary>
    public int Unreadable { get; init; }

    /// <summary>How many fit but for the people in them, since it is not known whether somebody was there.</summary>
    public int NobodyCounted { get; init; }

    /// <summary>
    /// All of them in a few words, in the order they happened and with the newest always there; none when something
    /// particular was looked for.
    /// </summary>
    public string? Brief { get; init; }

    /// <summary>An answer with nothing but how it went.</summary>
    public static EventLines Of(EventLookUp how) => new(how, []);
}
