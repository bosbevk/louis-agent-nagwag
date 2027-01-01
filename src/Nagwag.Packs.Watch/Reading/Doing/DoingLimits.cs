namespace Nagwag.Packs.Watch.Reading.Doing;

/// <summary>How long a model may take to say what is done, and how much of its answer is read.</summary>
/// <param name="AnswerTokens">The most tokens it may answer.</param>
/// <param name="LongestAnswer">The most time it may take.</param>
/// <param name="Steps">The most things that happened that are asked for and read.</param>
/// <param name="WhatLetters">The most letters of what a step is about.</param>
/// <param name="NowLetters">The most letters of what is done now.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record DoingLimits(int AnswerTokens, TimeSpan LongestAnswer, int Steps, int WhatLetters, int NowLetters)
{
    /// <summary>The most people whose looks are read.</summary>
    public const int MostPersons = 10;

    /// <summary>The room for one optional activity observation during the watch.</summary>
    internal static DoingLimits Watch { get; } = new(
        AnswerTokens: 300, LongestAnswer: TimeSpan.FromSeconds(15), Steps: 1, WhatLetters: 40, NowLetters: 80);
}
