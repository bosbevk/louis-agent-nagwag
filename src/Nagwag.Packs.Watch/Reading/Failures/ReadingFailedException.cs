namespace Nagwag.Packs.Watch.Reading.Failures;

/// <summary>
/// The pictures were not read, with why as a code. It holds nothing the model or its service said, since either may
/// repeat what stands in a picture.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public sealed class ReadingFailedException(ReadingFailure why) : Exception(null)
{
    /// <summary>Why they were not read.</summary>
    public ReadingFailure Why { get; } = why;

    /// <summary>What was wrong with the form, for the log; none when that isn't why, or nobody looked closer.</summary>
    public FormFault? Fault { get; init; }

    /// <summary>What a form with nothing in it held, by our own names and counts; none for any other failure.</summary>
    public string? Shape { get; init; }
}
