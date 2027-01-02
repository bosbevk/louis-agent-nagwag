namespace Nagwag.Bench.Cli.Telling.Drawing;

/// <summary>A text of the chat's own: its words and how they are meant, but no colours or columns.</summary>
/// <param name="Words">
/// The words, on one line or more. A line may begin with its time, or with the sign of what a helper found.
/// </param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record ChatText(string Words)
{
    /// <summary>How it is meant.</summary>
    public ChatVoice Voice { get; init; }

    /// <summary>When a sensor noticed what this tells of, which a photo may still join; none for all else.</summary>
    public DateTimeOffset? NoticedAt { get; init; }

    /// <summary>Whether a sensor noticed it from its first reading on, so a photo of nobody leaves it unsaid.</summary>
    public bool IsFromTheStart { get; init; }

    /// <summary>Whether it goes on under the lines before it, so no time of its own is looked for in it.</summary>
    public bool Hangs { get; init; }

    /// <summary>
    /// The time the line above it begins with, so this begins under that line's words; none under a helper's rows.
    /// </summary>
    public string? Under { get; init; }

    /// <summary>The words with a time of their own, for when an answer has come between it and those lines.</summary>
    public string? Alone { get; init; }

    /// <summary>Whether another helper still looks at the same photo, so more of it may follow.</summary>
    public bool HasMore { get; init; }

    /// <summary>
    /// Whether it tells of somebody who is there or may be, or of a look that failed, so no answer holds it back long.
    /// </summary>
    public bool IsWarning => Voice is ChatVoice.Unsure or ChatVoice.Wrong || Leaves is WhoIsThere.Somebody;

    /// <summary>Who is there, as whoever read this knows it.</summary>
    public WhoIsThere Leaves { get; init; }

    /// <summary>These words, said by the Eye and sure.</summary>
    public static implicit operator ChatText(string words) => new(words);
}
