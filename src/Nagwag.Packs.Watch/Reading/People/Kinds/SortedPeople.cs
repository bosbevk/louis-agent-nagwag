using System.Text.Json;

namespace Nagwag.Packs.Watch.Reading.People.Kinds;

/// <summary>A model's list of people with its animals apart.</summary>
/// <param name="People">Everybody else as the model wrote them, with no kind any more; none when it wrote none.</param>
/// <param name="AreUnclear">Of each of them, whether it may as well be an animal.</param>
/// <param name="Animals">What each animal is called, and all that was written of it.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SortedPeople(string? People, IReadOnlyList<bool> AreUnclear,
    IReadOnlyList<(string Name, JsonElement Said)> Animals);
