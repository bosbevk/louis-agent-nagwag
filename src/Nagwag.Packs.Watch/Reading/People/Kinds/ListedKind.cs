using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.People.Kinds;

/// <summary>
/// What somebody or something on the list of people is, which a model says before anything on who they are. A weak one
/// takes a dog that stands up for a person.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum ListedKind
{
    /// <summary>A person, however they stand, sit or lie.</summary>
    [WireName("person")] Person,

    /// <summary>A cat.</summary>
    [WireName("cat")] Cat,

    /// <summary>A dog.</summary>
    [WireName("dog")] Dog,

    /// <summary>Another animal, or one that can't be made out.</summary>
    [WireName("other_animal")] OtherAnimal,

    /// <summary>The picture doesn't show whether it is a person or an animal.</summary>
    [WireName("cannot_tell")] CannotTell
}
