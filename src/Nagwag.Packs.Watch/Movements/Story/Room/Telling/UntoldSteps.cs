using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling;

/// <summary>What happened in a visit and the person wasn't told of yet, the oldest first.</summary>
/// <param name="limits">How much is remembered.</param>
internal sealed class UntoldSteps(RoomLimits limits)
{
    private readonly List<RoomStep> _steps = [];

    /// <summary>Whether somebody came or went and the person still has to hear of it.</summary>
    public bool OwesAPerson => _steps.Exists(step => step.IsOwedOfAPerson);

    /// <summary>Whether so many people are there that nobody is told of each of them.</summary>
    public bool IsOfACrowd { get; set; }

    /// <summary>All of them, as they are now.</summary>
    public IReadOnlyList<RoomStep> List() => [.. _steps];

    /// <summary>The person was told of these.</summary>
    public void Remove(IReadOnlyList<RoomStep> told) => _steps.RemoveAll(told.Contains);

    /// <summary>Whether one of them says a doubt about this one already.</summary>
    public bool HasDoubtOf(RoomMember member) => _steps.Exists(step => step.HasDoubtOf(member));

    /// <summary>Keeps a step for the person, and for the story of the one it is about.</summary>
    /// <param name="member">Whom it is about; none when that is nobody in particular.</param>
    /// <param name="at">When its picture was taken, in UTC.</param>
    /// <param name="kind">What happened.</param>
    /// <param name="words">What goes with it.</param>
    /// <param name="mustBeTold">
    /// Whether the person has to hear of it. That a vehicle only stands there never has to by itself.
    /// </param>
    /// <param name="isAside">Whether it stays in the story alone.</param>
    /// <param name="shownAt">When the photo was taken that shows it best; none when that is the picture.</param>
    public void Note(RoomMember? member, DateTimeOffset at, StepKind kind, string words, bool mustBeTold,
        bool isAside = false, DateTimeOffset? shownAt = null)
    {
        var step = member?.MakeStep(at, kind, words, mustBeTold, limits.SameStepAgainAfter) ??
                   new RoomStep(at, kind, "", words) { MustBeTold = mustBeTold };
        if (shownAt is not null) step = step with { ShownAt = shownAt };
        member?.Note(step, limits.Steps);
        if (!isAside && !(IsOfACrowd && step.IsOfOneInACrowd)) Keep(step);
    }

    /// <summary>Keeps this step for the person alone.</summary>
    public void Keep(RoomStep step)
    {
        _steps.Add(step);
        if (_steps.Count > limits.Untold) _steps.RemoveAt(Math.Max(_steps.FindIndex(one => !one.MustBeTold), 0));
    }

    /// <summary>Drops each step like this, since another says more of the same. Whether there was any.</summary>
    public bool Drop(Predicate<RoomStep> isSaid) => _steps.RemoveAll(isSaid) > 0;

    /// <summary>Drops what one line about a crowd says by itself.</summary>
    public void DropCrowd() => _steps.RemoveAll(step => step.IsOfOneInACrowd || step.Kind is StepKind.Crowd);
}
