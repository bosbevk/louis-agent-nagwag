using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene.Holes;

namespace Nagwag.Packs.Watch.Messages.Scene;

/// <summary>
/// The short lines a person reads when what the camera sees changes, and the words that fill them. None says that
/// nobody is there, since a spotter can't know that.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum SceneMessage
{
    [Description("I see a person {Place}.")]
    [Holes(typeof(PlaceHoles))]
    Person,

    [Description("I see an animal {Place}.")]
    [Holes(typeof(PlaceHoles))]
    Animal,

    [Description("Another person is {Place}. I see {Count} people now.")]
    [Holes(typeof(AnotherHoles))]
    AnotherPerson,

    [Description("Another animal is {Place}. I see {Count} animals now.")]
    [Holes(typeof(AnotherHoles))]
    AnotherAnimal,

    [Description("I see one person now.")]
    OnePerson,

    [Description("I see one animal now.")]
    OneAnimal,

    [Description("I see {Count} people now.")]
    [Holes(typeof(CountHoles))]
    People,

    [Description("I see {Count} animals now.")]
    [Holes(typeof(CountHoles))]
    Animals,

    [Description("I don't see them in the picture any more. They may still be there.")]
    NoPersonNow,

    [Description("I don't see an animal in the picture any more. It may still be there.")]
    NoAnimalNow,

    [Description("The person went from the {From} to the {To}.")]
    [Holes(typeof(MovedHoles))]
    ThePersonWent,

    [Description("A person went from the {From} to the {To}.")]
    [Holes(typeof(MovedHoles))]
    APersonWent,

    [Description("The animal went from the {From} to the {To}.")]
    [Holes(typeof(MovedHoles))]
    TheAnimalWent,

    [Description("An animal went from the {From} to the {To}.")]
    [Holes(typeof(MovedHoles))]
    AnAnimalWent,

    [Description("two")]
    Two,

    [Description("three")]
    Three,

    [Description("four")]
    Four,

    [Description("five")]
    Five,

    [Description("on the left")]
    OnTheLeft,

    [Description("in the middle")]
    InTheMiddle,

    [Description("on the right")]
    OnTheRight,

    [Description("left")]
    Left,

    [Description("middle")]
    Middle,

    [Description("right")]
    Right
}
