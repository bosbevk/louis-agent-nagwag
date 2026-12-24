using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.Form;

/// <summary>
/// How many people the pictures seem to show, all of them together. It is what a model says it sees, never proof that
/// nobody is there.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum PeopleSeen
{
    /// <summary>The model sees nobody.</summary>
    [WireName("none")] None,

    /// <summary>It sees one person.</summary>
    [WireName("one")] One,

    /// <summary>It sees more than one.</summary>
    [WireName("more_than_one")] MoreThanOne,

    /// <summary>The pictures don't let it tell.</summary>
    [WireName("cannot_tell")] CannotTell
}
