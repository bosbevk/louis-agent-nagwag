namespace Nagwag.Packs.Watch.Messages.Speaking.Holes;

/// <summary>How many characters the words have, as a person counts them, and the most that are said at once.</summary>
public sealed record TooManyLettersHoles(int Letters, int MostLetters);
