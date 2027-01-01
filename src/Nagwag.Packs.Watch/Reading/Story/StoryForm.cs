using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Comparing;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Reading.Story.Parsing;

namespace Nagwag.Packs.Watch.Reading.Story;

/// <summary>
/// The short form a watching model answers in: who and what is there, what they do and hold, and no line more. The
/// count stands right behind what the close-ups show, so it is there however soon an answer breaks off.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class StoryForm
{
    /// <summary>The whole form, which the shorter ones are made from.</summary>
    private static readonly JsonElement Whole =
        ((ChatResponseFormatJson)ChatResponseFormat.ForJsonSchema<Answer>(FormWire.Options)).Schema!.Value;

    /// <summary>The form as a model is asked for it.</summary>
    /// <param name="hasPeople">Whether a list of people goes along to hold those in the picture against.</param>
    /// <param name="hasOthers">Whether one of animals and things does.</param>
    /// <param name="hasPlaces">Whether the model is asked for places.</param>
    /// <param name="closeUps">How many close-ups go along to be judged one by one.</param>
    public static ChatResponseFormat FormatFor(bool hasPeople, bool hasOthers, bool hasPlaces, int closeUps)
    {
        var form = JsonObject.Create(Whole)!;
        OpinionFields.Fit(form, closeUps);
        string[] match = [NameOf(nameof(Person.Match)), NameOf(nameof(Person.Like))];
        string[] box = [NameOf(nameof(Person.Box))];
        LeaveOut(form, nameof(Answer.Persons), [.. hasPeople ? [] : match, .. hasPlaces ? [] : box]);
        LeaveOut(form, nameof(Answer.Others), [.. hasOthers ? [] : match, .. hasPlaces ? [] : box]);
        return ChatResponseFormat.ForJsonSchema(JsonSerializer.SerializeToElement(form), nameof(StoryReading));
    }

    /// <summary>
    /// What this answer says. What is wrong costs itself alone, and only an answer with no form or nothing in it is a
    /// failure.
    /// </summary>
    /// <param name="answer">What the model said.</param>
    /// <param name="limits">How much of it is read.</param>
    /// <param name="scale">How it counted places, when it was asked for them; none when it wasn't.</param>
    public static StoryReading Read(string answer, StoryLimits limits, PlaceScale? scale) =>
        new StoryParser(limits, scale).Read(answer);

    /// <summary>What a property of the form is called on the wire.</summary>
    public static string NameOf(string property) => JsonNamingPolicy.SnakeCaseLower.ConvertName(property);

    /// <summary>Takes these fields out of the entries of a list.</summary>
    private static void LeaveOut(JsonObject form, string list, string[] fields) =>
        TakeOut(form["properties"]![NameOf(list)]!["items"]!.AsObject(), fields);

    /// <summary>Takes these fields, by their names on the wire, out of a form or an entry of one.</summary>
    public static void TakeOut(JsonObject form, params IReadOnlyList<string> fields)
    {
        var required = form["required"]!.AsArray();
        foreach (var field in fields)
        {
            form["properties"]!.AsObject().Remove(field);
            required.Remove(required.Single(name => name!.GetValue<string>() == field));
        }
    }

    /// <summary>The form's parts, in the order they are answered.</summary>
    internal sealed record Answer(IReadOnlyList<CloseUpSeen> Closeups, string What, int? People, bool WritingToYou,
        IReadOnlyList<Person> Persons, IReadOnlyList<Other> Others, string Changed, string CannotSee,
        SomebodySeen Somebody);

    /// <summary>One person of the newest picture.</summary>
    internal sealed record Person(PersonWord Kind, ListMatch Match, int? Like, StorySpot Spot,
        IReadOnlyList<int> Box, PersonPosture Posture, string Does, string Holds, ClothingKind Clothing,
        ClothingColour Colour, HatKind Hat, ShoeKind Shoes, HairKind Hair, FaceKind Face, AgeKind Age);

    /// <summary>One animal or thing of it.</summary>
    internal sealed record Other(OtherKind Kind, string Name, ListMatch Match, int? Like, StorySpot Spot,
        IReadOnlyList<int> Box, string Does, ClothingColour Colour, OtherSize Size);
}
