using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Looking.Cases;

namespace Nagwag.Bench.Checks.Looking.Asking;

/// <summary>The one form every call is answered in, with fixed choices.</summary>
/// <param name="People">Who is there.</param>
/// <param name="Steps">What they do, in order.</param>
/// <param name="CannotSee">What can't be told from the photos.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
public sealed record LookAnswer(IReadOnlyList<LookAnswer.Person> People, IReadOnlyList<LookAnswer.Step> Steps,
    string CannotSee)
{
    /// <summary>How the form is written and read: nothing missing, nothing extra.</summary>
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver()
    };

    /// <summary>The form as a model is asked for it.</summary>
    public static ChatResponseFormatJson Format { get; } = ChatResponseFormat.ForJsonSchema<LookAnswer>(Wire);

    /// <summary>The form these words hold; none when they hold none.</summary>
    public static LookAnswer? Read(string words)
    {
        try
        {
            return JsonSerializer.Deserialize<LookAnswer>(words, Wire);
        }
        catch (Exception broken) when (broken is JsonException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Whom somebody looks like.</summary>
    public enum Likeness
    {
        /// <summary>Man 1.</summary>
        Man1,

        /// <summary>Somebody who isn't man 1.</summary>
        SomebodyElse,

        /// <summary>The photo doesn't say.</summary>
        CannotTell
    }

    /// <summary>How much of somebody shows.</summary>
    public enum Visibility
    {
        /// <summary>All of them.</summary>
        Whole,

        /// <summary>A part.</summary>
        Partly,

        /// <summary>Hardly anything.</summary>
        Hardly
    }

    /// <summary>Somebody in the photos.</summary>
    public sealed record Person(Likeness Like, Visibility Seen, bool Sure, string Where);

    /// <summary>Something done, in the photo of this number.</summary>
    public sealed record Step(int Photo, StepKind Kind, string Words, bool Sure);
}
