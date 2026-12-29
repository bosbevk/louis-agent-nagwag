namespace Nagwag.Packs.Watch.Reading.Story;

/// <summary>How long an answer in the short form may be, and how much of it is read.</summary>
/// <param name="AnswerTokens">The most tokens a model may answer.</param>
/// <param name="FewLetters">The most letters of what somebody does or holds, and of what a thing is called.</param>
/// <param name="LineLetters">The most letters of a line.</param>
/// <param name="Entries">The most people that are read, and the most others.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record StoryLimits(int AnswerTokens, int FewLetters, int LineLetters, int Entries)
{
    /// <summary>
    /// The limits a program runs with. There is room for a handful of people, and a small model on a person's own
    /// computer still comes to its end.
    /// </summary>
    public static StoryLimits Default { get; } =
        new(AnswerTokens: 1200, FewLetters: 80, LineLetters: 200, Entries: 20);
}
