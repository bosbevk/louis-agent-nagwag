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
    public void Note(RoomMember? member, DateTimeOffset at, StepKind kind, string words, bool mustBeTold)
    {
        var goesAlong = mustBeTold && member?.OnlyStands(kind) is true;
        mustBeTold = mustBeTold && !goesAlong;
        var step = new RoomStep(at, kind, member?.Name.Tell() ?? "", words)
        {
            Of = member,
            How = member?.Last,
            IsOfAPerson = member is { Other: null },
            IsUnsure = member is { IsUnsure: true },
            MustBeTold = mustBeTold,
            GoesAlong = goesAlong,
            IsRepeat = !mustBeTold && member?.TakeAsNews(kind, words, at, limits.SameStepAgainAfter) is false
        };
        member?.Note(step, limits.Steps);
        _steps.Add(step);
        if (_steps.Count > limits.Untold) _steps.RemoveAt(Math.Max(_steps.FindIndex(one => !one.MustBeTold), 0));
    }
}
