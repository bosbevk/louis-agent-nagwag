using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Tests.Movements.Story.Room;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.LookingOn;

/// <summary>
/// Somebody who walks about: getting up, crossing and sitting down are each a step the AI is woken for, and so are the
/// same steps back and forth, unless a person set a time for those.
/// </summary>
public sealed class WalkingTests
{
    /// <summary>
    /// Which steps come of it, and that none of them has to be told: the AI weighs them. Only that he came has to be.
    /// </summary>
    [Test]
    public async Task WhoGetsUpCrossesAndSitsDown_WakesTheAiForEach()
    {
        await using var visit = new FollowRig();
        var room = new PlayedVisit();
        var steps = new List<IReadOnlyList<RoomStep>>();
        (string Posture, string Spot, string Does)[] walk =
        [
            ("sitting", "left", "types"), ("standing", "left", "types"), ("walking", "middle", "walks across"),
            ("walking", "right", "walks across"), ("sitting", "right", "reads")
        ];
        foreach (var (at, (posture, spot, does)) in walk.Index())
        {
            visit.Show(FollowRig.AMan(does, posture, at == 0 ? null : 1, spot));
            await visit.LookAsync();
            room.See(PlayedVisit.Who("man hoodie black none boots 1", posture, does, spot: spot));
            steps.Add(room.Last.Untold);
        }

        Assert.Multiple(() =>
        {
            Assert.That(visit.Rig.Calls, Has.Count.EqualTo(5));
            Assert.That(visit.Steps, Is.EqualTo((string[])["Somebody in a black hoodie is sitting on the left."]));
            Assert.That(steps.Select(look => look.Select(step => step.Kind)), Is.EqualTo(new StepKind[][]
            {
                [StepKind.Came], [StepKind.Posture, StepKind.Does],
                [StepKind.Posture, StepKind.Moved, StepKind.Does], [StepKind.Moved, StepKind.Does],
                [StepKind.Posture, StepKind.Does]
            }));
            Assert.That(steps.SelectMany(look => look).Where(step => step.MustBeTold).Select(step => step.Kind),
                Is.EqualTo((StepKind[])[StepKind.Came]));
        });
    }

    /// <summary>Pacing up and down wakes the AI each time, as the program comes.</summary>
    [Test]
    public async Task WhoPacesUpAndDown_WakesTheAiEachTime() =>
        Assert.That(await PaceAsync(WakeLimits.Default), Is.EqualTo(Enumerable.Range(2, 24)));

    /// <summary>
    /// With a time set it wakes the AI for each place once, and once more after that long, so it isn't forgotten.
    /// </summary>
    [Test]
    public async Task WithATimeSet_ItWakesTheAiForEachPlaceOnce_AndAgainThatMuchLater()
    {
        var calls = await PaceAsync(WakeLimits.Default with { SameStepAgainAfter = TimeSpan.FromMinutes(1) });

        // He came, was on the right after three seconds and on the left after six; a minute later each is news again.
        Assert.That((calls[0], calls[1], calls[19], calls[20], calls[21], calls[23]),
            Is.EqualTo((2, 3, 3, 4, 5, 5)));
    }

    /// <summary>How often the AI was woken by the end of each of 24 looks at a man who goes to and fro.</summary>
    private static async Task<IReadOnlyList<int>> PaceAsync(WakeLimits limits)
    {
        await using var visit = new FollowRig(most: limits);
        visit.Show(FollowRig.AMan("walks", "walking"));
        await visit.LookAsync();
        var calls = new List<int>();
        for (var look = 1; look <= 24; look++)
        {
            visit.Show(FollowRig.AMan("walks", "walking", like: 1, spot: look % 2 == 0 ? "left" : "right"));
            await visit.LookAsync();
            calls.Add(visit.Rig.Calls.Count);
        }

        return calls;
    }
}
