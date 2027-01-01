using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Reading.Doing.Parsing;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Reading.Story.Parsing;

namespace Nagwag.Packs.Watch.Reading.Doing;

/// <summary>The form a model answers in when it says what is done: what happened and what goes on now.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class DoingForm
{
    /// <summary>The whole form, of which some fields are asked with close-ups and some without.</summary>
    private static readonly JsonElement Whole =
        ((ChatResponseFormatJson)ChatResponseFormat.ForJsonSchema<Answer>(FormWire.Options)).Schema!.Value;

    /// <summary>The form as a model is asked for it, with this many close-ups.</summary>
    public static ChatResponseFormat FormatFor(int closeUps)
    {
        var form = JsonObject.Create(Whole)!;
        OpinionFields.Fit(form, closeUps);
        return ChatResponseFormat.ForJsonSchema(JsonSerializer.SerializeToElement(form), nameof(DoingReading));
    }

    /// <summary>
    /// What this answer says. What is wrong costs itself alone, and only an answer with no form or nothing in it is a
    /// failure.
    /// </summary>
    /// <param name="answer">What the model said.</param>
    /// <param name="photos">The small photos it was asked about.</param>
    /// <param name="limits">How much of it is read.</param>
    public static DoingReading Read(string answer, IReadOnlyList<DoingPhoto> photos, DoingLimits limits) =>
        new DoingParser(photos, limits).Read(answer);

    /// <summary>The form's parts, in the order they are answered.</summary>
    internal sealed record Answer(IReadOnlyList<CloseUpSeen> Closeups, string What, IReadOnlyList<Step> Steps,
        string Now, DoingSeen Seen, SomebodySeen Somebody, int? People, IReadOnlyList<Looks> Persons);

    /// <summary>One thing that happened.</summary>
    internal sealed record Step(DoingWho Who, DoingKind Kind, int From, int To, string What);

    /// <summary>How one person looks. It stands last, so an answer that runs out of room loses nothing else.</summary>
    internal sealed record Looks(StorySpot Spot, HairKind Hair, FaceKind Face, AgeKind Age);
}
