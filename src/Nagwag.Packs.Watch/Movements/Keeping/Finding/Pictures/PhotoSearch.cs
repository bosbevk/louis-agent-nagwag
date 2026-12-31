namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;

/// <summary>Which kept photos are looked for.</summary>
/// <param name="What">When they were taken, and any of the words that were read on them.</param>
/// <param name="OnlySure">Whether somebody who may be no person doesn't count.</param>
/// <param name="Event">The only event they may be of, by its name; empty for any.</param>
/// <param name="Number">The one photo of that event, from 1; 0 for all of them.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PhotoSearch(EventSearch What, bool OnlySure = false, string Event = "", int Number = 0)
{
    /// <summary>The most photos that open together.</summary>
    public const int MostPhotos = 12;

    /// <summary>One photo, by its event's name and its number there.</summary>
    public static PhotoSearch ForOne(string name, int number) =>
        new(new EventSearch(null, null, null, [], PeopleWanted.Any), Event: name.Trim(), Number: number);
}
