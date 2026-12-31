using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.Reading.Story.Asking;

/// <summary>All that goes to a model with one look at what goes on.</summary>
/// <param name="Pictures">The pictures, the oldest first. The form is about the last one.</param>
/// <param name="People">The people to hold those in it against.</param>
/// <param name="Others">The animals and things to do the same with.</param>
/// <param name="StorySoFar">What is known of the visit until now; empty when nothing is.</param>
/// <param name="Effort">How much the model may think. None is the quickest.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record StoryQuestion(IReadOnlyList<StoryPicture> Pictures, IReadOnlyList<ListedPerson> People,
    IReadOnlyList<ListedOther> Others, string StorySoFar, ReasoningEffort Effort = ReasoningEffort.None)
{
    /// <summary>
    /// Whether a smaller copy of each picture is enough, when <see cref="ReadingLimits.LookSide"/> says how large.
    /// </summary>
    public bool IsSmaller { get; init; }

    /// <summary>The close-ups of the newest picture that go along; none where nothing was found.</summary>
    public IReadOnlyList<CloseUp> CloseUps { get; init; } = [];
}
