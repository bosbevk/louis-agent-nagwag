using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.Story.Choices;

/// <summary>What something in a picture is that isn't a person.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum OtherKind
{
    /// <summary>A cat.</summary>
    [WireName("cat")] Cat,

    /// <summary>A dog.</summary>
    [WireName("dog")] Dog,

    /// <summary>Another animal, or one that can't be made out.</summary>
    [WireName("other_animal")] OtherAnimal,

    /// <summary>A vehicle.</summary>
    [WireName("vehicle")] Vehicle,

    /// <summary>Any other thing that matters.</summary>
    [WireName("thing")] Thing
}
