using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Maybe;

/// <summary>What one answer about a photo came to, once it was held against what the person finder found.</summary>
/// <param name="Photo">The photo, or the newest of a few.</param>
/// <param name="Verdict">What the program makes of it; none when neither could say anything.</param>
/// <param name="Model">What the model says.</param>
/// <param name="Counted">How many people it counts.</param>
/// <param name="Sure">How many of them are sure, with <see cref="PersonVerdict.Person"/>.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record WeighedLook(EyePhoto Photo, PersonVerdict? Verdict, ModelSaid Model, int Counted, int Sure)
{
    /// <summary>The score from which a box is more likely somebody than not.</summary>
    private const double LikelySomebody = 0.5;

    /// <summary>Whether the finder looked at it. If not, no place here says nothing of who is there.</summary>
    public bool HasLooked { get; init; }

    /// <summary>The people it found.</summary>
    public IReadOnlyList<FoundPerson> Found { get; init; } = [];

    /// <summary>
    /// How many people there are when only one number can be told: the larger of the model's count and the finder's
    /// boxes that are more likely somebody than not.
    /// </summary>
    public int About => Math.Max(Math.Max(Counted, Sure),
        Found.Count(one => one is { MayBeAnimal: false, Score: >= LikelySomebody }));

    /// <summary>The numbers of those who are still followed, found in this photo or not.</summary>
    public IReadOnlyList<long> Followed { get; init; } = [];

    /// <summary>Whether the model called a close-up a person, or couldn't make it out.</summary>
    public bool IsUnclear { get; init; }

    /// <summary>
    /// Whether it is an ordinary look, whose sure people the visit's own story tells of. A burst's are told by nobody.
    /// </summary>
    public bool IsInTheStory { get; init; }

    /// <summary>Whether the model sees nobody in it, whatever the finder found.</summary>
    public bool SeesNobody => this is { Model: ModelSaid.Nobody, Counted: 0, IsUnclear: false };
}
