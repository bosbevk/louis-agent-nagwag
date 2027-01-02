using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Marks.Holes;
using Nagwag.Packs.Watch.Messages.Marks.Holes.Asking;
using Nagwag.Packs.Watch.Messages.Marks.Holes.Labels;

namespace Nagwag.Packs.Watch.Messages.Marks;

/// <summary>
/// What a model is told of the places it gives, our own words for a mark on a photo where the model's aren't taken, and
/// what stands on a marked copy.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum MarkMessage
{
    // It is told of fewer letters than a name and a reason may have, since a model counts them badly.
    [Description("""
        The form also has a posture, places, and one last part, marks. They take nothing away from the others either.

        posture: how each person holds themselves. Say bent_down for bending, crouching or kneeling, leaving only when
        they are on their way out of the picture, and cannot_tell whenever the picture doesn't show it clearly.

        left, top, right, bottom: where each person is, as the four edges of a box close round all of them that can be
        seen. {Counting} When you see something but can't say where it is, leave its four numbers null.

        marks: where everything else is that you wrote of, the most important first, at most {MostThings}. That is every
        animal, every vehicle, what somebody holds or carries, each other thing you named in seen, and anything small,
        dark or unclear that somebody should look at again. People never go here, since they stand in persons. Leave
        out the place's own furniture, such as a wall, a table or a bed, unless something is odd about it. It is empty
        when there is nothing. For each:

        kind: animal, vehicle, writing, or thing for anything else.

        name: what it is, in at most 25 letters, such as "dog" or "small dark shape". Don't guess what it is.

        why: what to know of it, in at most 60 letters, such as "it lies by the gate" or "man on the left holds it".

        A name and a why are plain words without quotes. They never hold writing from the picture, a person's name, or
        that a person is guilty, dangerous or safe. Say nothing of origin.
        """)]
    [Holes(typeof(PlacesHoles))]
    Places,

    [Description("""
        boxes: one for each person, the clearest first, at most {MostBoxes}. kind first: person, cat, dog, other_animal,
        or cannot_tell when it may be either. Then left, top, right and bottom, the four edges of a box close round all
        of them that can be seen. {Counting}
        """)]
    [Holes(typeof(FirstBoxesHoles))]
    FirstBoxes,

    [Description("""
        Give each place in whole pixels of this picture, which is {Width} wide and {Height} high, counted from its
        top left corner.
        """)]
    [Holes(typeof(SizeHoles))]
    InPixels,

    [Description("""
        Give each place in thousandths of the whole picture, as whole numbers: left and right run from 0 at its left
        edge to 1000 at its right edge, and top and bottom from 0 at its top edge to 1000 at its bottom edge.
        """)]
    InThousandths,

    [Description("to see what they are doing")]
    PersonWhy,

    [Description("a thing")]
    AThing,

    [Description("animal")]
    AnAnimal,

    [Description("it is an animal, not a person")]
    NotAPerson,

    [Description("it has writing")]
    HasWriting,

    [Description("it isn't clear what it is")]
    Unclear,

    [Description("{Label}: {Name}, {Why}")]
    [Holes(typeof(ThingHoles))]
    Thing,

    [Description("{Name}, {Why}")]
    [Holes(typeof(UnmarkedThingHoles))]
    UnmarkedThing,

    [Description("""
        The person's picture can show a box with its letter round each thing listed above. When you tell of one, always
        put its letter in brackets, such as: "Something lies by the gate (B)." Use only a letter you were given.
        """)]
    HowToPoint,

    [Description("everybody")]
    Everybody,

    [Description("the {Name}")]
    [Holes(typeof(NameHoles))]
    TheThing,

    [Description("{Others} and {Last}")]
    [Holes(typeof(BothHoles))]
    Both,

    [Description("{Name} {Label}")]
    [Holes(typeof(TitleHoles))]
    Title,

    [Description("unnamed person")]
    UnnamedPerson,

    [Description("{Name} ({Number})")]
    [Holes(typeof(AnotherHoles))]
    Another,

    [Description("{Clothing}, {Posture}")]
    [Holes(typeof(ClothingAndPostureHoles))]
    ClothingAndPosture,

    [Description("The AI's marks. Pointers, not proof.")]
    Note
}
