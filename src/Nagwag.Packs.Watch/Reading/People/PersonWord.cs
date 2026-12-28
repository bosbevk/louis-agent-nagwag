using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.People;

/// <summary>What somebody in a picture is called, before their number.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum PersonWord
{
    /// <summary>The picture shows clearly that it is a man.</summary>
    [WireName("man")] Man,

    /// <summary>It shows clearly that it is a woman.</summary>
    [WireName("woman")] Woman,

    /// <summary>It shows clearly that it is a child.</summary>
    [WireName("child")] Child,

    /// <summary>It shows somebody, and not clearly which of those.</summary>
    [WireName("person")] Person
}
