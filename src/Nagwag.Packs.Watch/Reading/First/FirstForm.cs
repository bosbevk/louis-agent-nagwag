using LouisAgent.Choices;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Reading.First;

/// <summary>The very short form a model answers in at first sight: four fields, each looked at here.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class FirstForm
{
    /// <summary>The most people an answer is believed to count.</summary>
    private const int MostCounted = 30;

    /// <summary>The form as a model is asked for it.</summary>
    public static ChatResponseFormat Format { get; } = ChatResponseFormat.ForJsonSchema(
        AIJsonUtilities.CreateJsonSchema(typeof(FirstSight), serializerOptions: FormWire.Options,
            inferenceOptions: new AIJsonSchemaCreateOptions
            {
                IncludeSchemaKeyword = true,
                TransformOptions = new AIJsonSchemaTransformOptions { RequireAllProperties = true }
            }),
        nameof(FirstSight));

    /// <summary>What these words say at first sight. What isn't the form is a failure.</summary>
    public static FirstSight Read(string said)
    {
        var form = FormWire.Parse<FirstSight>(said, (nameof(FirstSight.Who), sight => sight.Who.Wire()),
            (nameof(FirstSight.Where), sight => sight.Where.Wire()));
        return form is { Count: >= 0 and <= MostCounted }
            ? form
            : throw new ReadingFailedException(ReadingFailure.NotTheForm);
    }
}
