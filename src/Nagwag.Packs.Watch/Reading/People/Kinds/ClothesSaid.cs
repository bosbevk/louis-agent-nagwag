using System.Text.Json;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Packs.Watch.Reading.People.Kinds;

/// <summary>Whether what a model wrote of somebody's looks has clothes in it, which hardly any animal wears.</summary>
internal static class ClothesSaid
{
    /// <summary>The garments, hats and shoes by their words. A colour is none: a dog is brown too.</summary>
    private static readonly (string Part, string[] Worn)[] Worn =
    [
        (nameof(PersonLooks.Clothing), WordsBut(ClothingKind.Other, ClothingKind.CannotTell)),
        (nameof(PersonLooks.Hat), WordsBut(HatKind.None, HatKind.Other, HatKind.CannotTell)),
        (nameof(PersonLooks.Shoes), WordsBut(ShoeKind.Barefoot, ShoeKind.CannotTell))
    ];

    /// <summary>Whether these looks name anything that is worn.</summary>
    public static bool IsDressed(JsonElement looks) => Worn.Any(one =>
        looks.TryGetProperty(JsonNamingPolicy.SnakeCaseLower.ConvertName(one.Part), out var said) &&
        said.ValueKind is JsonValueKind.String && one.Worn.Any(word => said.ValueEquals(word)));

    /// <summary>The words of all these choices but some.</summary>
    private static string[] WordsBut<TChoice>(params TChoice[] left)
        where TChoice : struct, Enum => [.. Enum.GetValues<TChoice>().Except(left).Select(choice => choice.Wire())];
}
