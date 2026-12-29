using Nagwag.Bench.Checks.Looking.Cases;

namespace Nagwag.Bench.Checks.Looking.Asking;

/// <summary>One call the trial will make.</summary>
/// <param name="Model">The model asked.</param>
/// <param name="Case">The case.</param>
/// <param name="HasStory">Whether the story goes along.</param>
/// <param name="Time">Which of the repeats, from 1.</param>
/// <param name="Photos">The photos sent, in order; in a same case the known one and the one asked about.</param>
public sealed record PlannedCall(string Model, LookCase Case, bool HasStory, int Time,
    IReadOnlyList<CasePhoto> Photos)
{
    /// <summary>The photo this call asks about: the last one sent.</summary>
    public CasePhoto Asked => Photos[^1];

    /// <summary>The files a person looks at to check it.</summary>
    public string Files => string.Join(", ", Photos.Select(photo => photo.File));

    /// <summary>
    /// Every call of the trial, in the order it is made: one model all through before the next, and each case with and
    /// without its story, this many times.
    /// </summary>
    public static IReadOnlyList<PlannedCall> All(IReadOnlyList<LookCase> cases, IReadOnlyList<string> models,
        int times) =>
    [
        .. from model in models
           from one in cases
           from story in new[] { true, false }
           from time in Enumerable.Range(1, times)
           from photos in SentIn(one)
           select new PlannedCall(model, one, story, time, photos)
    ];

    /// <summary>The photos of each call for this case.</summary>
    private static IEnumerable<IReadOnlyList<CasePhoto>> SentIn(LookCase one) => one.Kind == LookKind.Same
        ? one.Photos.Skip(1).Select(IReadOnlyList<CasePhoto> (photo) => [one.Photos[0], photo])
        : [one.Photos];
}
