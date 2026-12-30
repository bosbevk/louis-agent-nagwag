using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Reading.Doing.Parsing;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Reading.Doing;

/// <summary>The form a model answers in when it says what is done: what happened and what goes on now.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class DoingForm
{
    /// <summary>The form as a model is asked for it.</summary>
    public static ChatResponseFormat Format { get; } =
        ChatResponseFormat.ForJsonSchema<Answer>(FormWire.Options, nameof(DoingReading));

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
    internal sealed record Answer(IReadOnlyList<Step> Steps, string Now, DoingSeen Seen);

    /// <summary>One thing that happened.</summary>
    internal sealed record Step(DoingWho Who, DoingKind Kind, int From, int To, string What);
}
