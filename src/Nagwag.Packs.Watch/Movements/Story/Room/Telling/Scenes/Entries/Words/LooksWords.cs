using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries.Words;

/// <summary>
/// What a person looks like, from the form's fixed choices alone. It has no choice for what a face is like, skin or
/// origin, and each part that wasn't seen says so.
/// </summary>
internal static class LooksWords
{
    /// <summary>The looks in words, such as "man, black hoodie, cap, feet not seen, glasses".</summary>
    public static string Tell(PersonWord word, PersonLooks? looks, PersonDetails details)
    {
        List<string> parts = word is PersonWord.Person ? [] : [word.Wire()];
        if (looks is not null && (looks.CountTelling() > 0 || looks.Hat is HatKind.None || AreClothesSeen(looks)))
            parts.AddRange([TellClothes(looks), TellHat(looks.Hat), TellShoes(looks.Shoes)]);
        else if (parts.Count > 0) parts.Add(MessageText.Format(SceneMessage.ClothesNotSeen));

        if (looks?.Carries is { } thing and not (CarriedThing.Nothing or CarriedThing.CannotTell))
        {
            var carried = thing is CarriedThing.Other ? MessageText.Format(SceneMessage.Something) : thing.Wire();
            parts.Add(SceneWords.Fill(SceneMessage.Carries, carried));
        }

        if (details != PersonDetails.NotSeen) parts.AddRange(TellDetails(details));
        else if (parts.Count > 0) parts.Add(MessageText.Format(SceneMessage.DetailsNotSeen));
        return parts.Count > 0 ? string.Join(", ", parts) : MessageText.Format(SceneMessage.NotSeen);
    }

    private static IEnumerable<string> TellDetails(PersonDetails details) =>
    [
        details.Hair is HairKind.CannotTell
            ? MessageText.Format(SceneMessage.HairNotSeen)
            : details.Hair.Wire().Replace('_', ' '),
        MessageText.Format(details.Face switch
        {
            FaceKind.BareFace => SceneMessage.NothingOnTheFace,
            FaceKind.Glasses => SceneMessage.Glasses,
            FaceKind.CoveredFace => SceneMessage.CoveredFace,
            _ => SceneMessage.FaceNotSeen
        }),
        details.Age is AgeKind.CannotTell
            ? MessageText.Format(SceneMessage.AgeNotSeen)
            : SceneWords.Fill(SceneMessage.AgeAsItLooks, details.Age.Wire())
    ];

    private static string TellClothes(PersonLooks looks)
    {
        var clothes = looks.TellClothing();
        if (clothes.Length == 0)
            return MessageText.Format(AreClothesSeen(looks) ? SceneMessage.OtherClothes : SceneMessage.ClothesNotSeen);
        if (looks.Colour is not ClothingColour.CannotTell) return clothes;

        return SceneWords.Fill(SceneMessage.ColourNotSeen, clothes);
    }

    private static bool AreClothesSeen(PersonLooks looks) =>
        looks is not { Clothing: ClothingKind.CannotTell, Colour: ClothingColour.CannotTell };

    private static string TellHat(HatKind hat) => hat switch
    {
        HatKind.CannotTell => MessageText.Format(SceneMessage.HeadNotSeen),
        HatKind.None => MessageText.Format(SceneMessage.NoHat),
        HatKind.Other => MessageText.Format(SceneMessage.SomeHat),
        _ => hat.Wire().Replace('_', ' ')
    };

    private static string TellShoes(ShoeKind shoes) =>
        shoes is ShoeKind.CannotTell ? MessageText.Format(SceneMessage.FeetNotSeen) : shoes.Wire();
}
