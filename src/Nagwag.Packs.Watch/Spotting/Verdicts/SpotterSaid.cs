using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Spotting.Verdicts;

/// <summary>What the spotter says of people, all its boxes of one question together.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum SpotterSaid
{
    /// <summary>It didn't look at all of it, which says nothing of who is there.</summary>
    [WireName("not_looked")] NotLooked,

    /// <summary>It looked and found no person.</summary>
    [WireName("none")] None,

    /// <summary>All it found may as well be an animal.</summary>
    [WireName("person_or_animal")] PersonOrAnimal,

    /// <summary>It found a person.</summary>
    [WireName("person")] Person
}
