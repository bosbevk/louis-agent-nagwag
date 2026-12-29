using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.People.Comparing;

/// <summary>
/// Whether somebody in a picture is on the list of those before. That it can't tell and that it is clearly somebody
/// else are two answers, since only the second is a reason for a new number.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum ListMatch
{
    /// <summary>They look like one on the list, whose number comes with it.</summary>
    [WireName("on_the_list")] OnTheList,

    /// <summary>The picture clearly shows somebody who isn't on it.</summary>
    [WireName("somebody_else")] SomebodyElse,

    /// <summary>The picture doesn't let it tell.</summary>
    [WireName("cannot_tell")] CannotTell
}
