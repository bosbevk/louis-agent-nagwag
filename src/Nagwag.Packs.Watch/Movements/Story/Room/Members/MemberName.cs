using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.People;
using Nagwag.Packs.Watch.Messages.People.Holes;
using Nagwag.Packs.Watch.Messages.Room;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Members;

/// <summary>
/// What one of a visit is called: a person by the chat's word and number, and the only cat of a visit "the cat". A
/// second one is "cat 2".
/// </summary>
/// <param name="What">What it is, in a word or a few.</param>
/// <param name="Which">Which one of those it is, counted from 1.</param>
/// <param name="IsPerson">Whether it is a person, whose number is always said.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record MemberName(string What, int Which, bool IsPerson)
{
    /// <summary>The signs a name may hold beside letters and figures. With any other it isn't shown.</summary>
    private const string SimpleSigns = " '-";

    /// <summary>What stands for the number of a person who has none yet. They are "a man" until then.</summary>
    private const int NoNumber = 0;

    /// <summary>What a model may put before a name.</summary>
    private static readonly string[] Articles = ["a ", "an ", "the "];

    /// <summary>What an animal or a thing is, with its colour where that is known: "white vehicle".</summary>
    public string InColour { get; private init; } = What;

    /// <summary>Whether neither its name nor its colour tells it from one that was there before it.</summary>
    public bool IsLikeAnother { get; private init; }

    /// <summary>Whether nobody else of the visit has this name, as more than one may be "a man".</summary>
    public bool IsTheirsAlone => !IsPerson || Which != NoNumber;

    /// <summary>The name of this person.</summary>
    public static MemberName NameOf(SeenPerson person) =>
        new(person.Word.Wire(), person.Number ?? NoNumber, IsPerson: true);

    /// <summary>The name of this animal or thing beside those that are taken.</summary>
    public static MemberName NameOf(StoryOther other, IEnumerable<MemberName> taken)
    {
        var what = WhatOf(other);
        List<MemberName> alike = [.. taken.Where(name => !name.IsPerson && name.What == what)];
        var inColour = AddColour(what, other.Colour);
        return new MemberName(what, alike.Select(name => name.Which).DefaultIfEmpty(0).Max() + 1, IsPerson: false)
        {
            InColour = inColour,
            IsLikeAnother = alike.Exists(name => name.InColour == inColour || inColour == what)
        };
    }

    private static string AddColour(string what, ClothingColour colour) =>
        colour is ClothingColour.CannotTell || what.Split(' ').Contains(colour.Wire())
            ? what
            : $"{colour.Wire()} {what}";

    /// <summary>The name as it is said.</summary>
    public string Tell()
    {
        if (IsPerson && Which == NoNumber)
        {
            var somebody = new WordsHoles(What);
            return MessageText.Format(RoomMessage.Somebody, somebody);
        }

        if (IsPerson || Which > 1)
        {
            var numbered = new NameHoles(What, Which);
            return MessageText.Format(PeopleMessage.Name, numbered);
        }

        var only = new WordsHoles(What);
        return MessageText.Format(RoomMessage.TheOnly, only);
    }

    /// <summary>A cat or a dog by our own word, and anything else by the model's when that is a plain name.</summary>
    private static string WhatOf(StoryOther other)
    {
        var name = other.Name.ToLowerInvariant().Trim();
        name = Articles.Where(name.StartsWith).Select(article => name[article.Length..].Trim()).FirstOrDefault(name);
        var isPlain = name.Length > 0 &&
                      name.All(letter => char.IsLetterOrDigit(letter) || SimpleSigns.Contains(letter));
        return other.Kind switch
        {
            OtherKind.Cat or OtherKind.Dog => other.Kind.Wire(),
            _ when isPlain => name,
            OtherKind.OtherAnimal => MessageText.Format(RoomMessage.AnAnimal),
            _ => other.Kind.Wire()
        };
    }
}
