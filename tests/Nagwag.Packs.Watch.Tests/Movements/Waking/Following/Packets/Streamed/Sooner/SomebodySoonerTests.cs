using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Reading.Turns;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Packets.Streamed.Sooner;

/// <summary>
/// Whoever the person finder has in a photo of the stream is looked at at once, and not after an older, empty photo.
/// </summary>
public sealed class SomebodySoonerTests
{
    private static readonly SpottedBox Dog = new(SpottedKind.Animal, new ViewArea(0.1, 0.3, 0.2, 0.6), 0.87);
    private static readonly SpottedBox Car = new(SpottedKind.Vehicle, new ViewArea(0.5, 0.3, 0.3, 0.3), 0.9);

    /// <summary>
    /// The times of 1 January 2027, from 14:08:45.9. The empty photo's description would have come at 57.3, and the
    /// finder had somebody in the photo of 51.4. That photo is the next the model gets, and no packet comes between.
    /// </summary>
    [Test]
    public async Task AnEmptyPhotoBeingRead_MakesWayForSomebody()
    {
        await using var stage = new SoonerStage();
        var clock = stage.Rig.Follow.Rig.Clock;
        var began = clock.GetUtcNow();
        stage.ShowDescriptions(() => stage.AfterAsync(TimeSpan.FromSeconds(11.4), FollowRig.Nobody),
            () => Task.FromResult(Woman()));
        stage.Rig.Follow.ShowCount(0);
        await stage.MoveAsync();

        await stage.TakeUntilToldAsync(1, photos: 11);
        Assert.That(stage.Rig.Follow.Steps, Is.Empty);
        stage.ShowSomebody();
        await stage.TakeUntilToldAsync(1);
        await stage.UntilToldAsync(1);

        Assert.That(stage.Rig.Follow.Steps[0], Does.Contain("red jacket"));
        Assert.That(clock.GetUtcNow() - began, Is.LessThan(TimeSpan.FromSeconds(11.4)));
        Assert.That(stage.Rig.Follow.Rig.Told[0].PhotoAt - began, Is.GreaterThan(TimeSpan.FromSeconds(5)));
        Assert.That(stage.Rig.Follow.Reader.Asks[1].Stop.IsCancellationRequested, Is.True);
        Assert.That(stage.Rig.Lines.Count(line => line.Contains("The person finder says none, the model nobody")),
            Is.EqualTo(1), "the empty photo is written down");
    }

    /// <summary>
    /// That nobody was in the photo let go isn't lost: whoever comes after it is somebody else, and the one before is
    /// told of as gone, in the same line or in one just before it.
    /// </summary>
    [Test]
    public async Task ThatNobodyWasThere_IsKept()
    {
        await using var stage = new SoonerStage();
        stage.ShowDescriptions(() => Task.FromResult(FollowRig.AMan()), Never, () => Task.FromResult(Woman()));
        stage.ShowSomebody();
        await stage.MoveAsync();
        await stage.UntilToldAsync(1);

        stage.Finder.Boxes = [];
        stage.Rig.Follow.ShowCount(0);
        await stage.Rig.TakeAsync(3);
        stage.Rig.Follow.Rig.MoveAfterSeconds(1);
        // The look for a movement takes a photo of after it.
        await stage.Rig.TakeAsync(2);
        await stage.UntilCountedAsync(2);
        stage.ShowSomebody();
        await stage.TakeUntilAsync(IsSheTold, photos: 8);
        await stage.Rig.Follow.Rig.UntilAsync(IsSheTold, "The line about her");

        var steps = stage.Rig.Follow.Steps.Skip(1).ToList();
        Assert.That(steps.Count(step => step!.Contains("gone")), Is.EqualTo(1));
        Assert.That(steps.FindIndex(step => step!.Contains("gone")),
            Is.LessThanOrEqualTo(steps.FindIndex(step => step!.Contains("red jacket"))));

        bool IsSheTold() => stage.Rig.Follow.Steps.Any(step => step!.Contains("red jacket"));
    }

    /// <summary>Whoever comes with a knife is warned of from that photo at once.</summary>
    [Test]
    public async Task AWarningInTheNewerPhoto_IsToldAtOnce()
    {
        await using var stage = new SoonerStage();
        stage.ShowDescriptions(Never, () => Task.FromResult(FollowRig.AMan(holds: "knife")));
        stage.Rig.Follow.ShowCount(0);
        await stage.MoveAsync();
        await stage.Rig.TakeAsync(3);
        stage.ShowSomebody();
        await stage.TakeUntilToldAsync(1);
        await stage.UntilToldAsync(1);

        await stage.Rig.Follow.Rig.UntilAsync(() => stage.Rig.Follow.Steps.Any(step => step!.Contains("knife")),
            "The warning");
    }

    /// <summary>
    /// A photo in which there may be somebody, an animal or a car that came is read to its end, since the next one may
    /// not show them.
    /// </summary>
    [TestCase("the model counts somebody")]
    [TestCase("an animal")]
    [TestCase("something faint")]
    [TestCase("a car that came")]
    public async Task WhatMayBeGoneInTheNext_IsReadToTheEnd(string what)
    {
        await using var stage = new SoonerStage();
        var release = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        stage.Finder.Vehicles = [];
        stage.ShowDescriptions(() => Task.FromResult(FollowRig.Nobody), () => release.Task,
            () => Task.FromResult(Woman()));
        stage.Rig.Follow.ShowCount(0);
        await stage.MoveAsync();
        await stage.Rig.Follow.UntilEndedAsync("nothing new", 1);

        stage.Rig.Follow.ShowCount(what == "the model counts somebody" ? 1 : 0);
        stage.Finder.Boxes = what == "an animal" ? [Dog] : [];
        stage.Finder.CallsForALook = what == "something faint";
        stage.Finder.Vehicles = what == "a car that came" ? [Car] : [];
        await stage.Rig.TakeAsync(2);
        stage.Rig.Follow.Rig.MoveAfterSeconds(1);
        // The look for a movement takes a photo of after it.
        await stage.Rig.TakeAsync(2);
        await stage.UntilCountedAsync(2);
        (stage.Finder.CallsForALook, stage.Finder.Vehicles) = (false, []);
        stage.ShowSomebody();
        await stage.Rig.TakeAsync(3);

        Assert.That(stage.Rig.Follow.Reader.Asks[3].Stop.IsCancellationRequested, Is.False);
        release.SetResult(FollowRig.Nobody);
    }

    /// <summary>
    /// With no new movement and no look due for long, somebody the finder has after an empty look is looked at at once.
    /// </summary>
    [Test]
    public async Task AfterAnEmptyLook_SomebodyIsLookedAtAtOnce()
    {
        await using var stage = new SoonerStage();
        stage.ShowDescriptions(() => Task.FromResult(FollowRig.Nobody), () => Task.FromResult(Woman()));
        stage.Rig.Follow.ShowCount(0);
        await stage.MoveAsync();
        await stage.Rig.Follow.UntilEndedAsync("nothing new", 1);

        stage.ShowSomebody();
        await stage.TakeUntilToldAsync(1);
        await stage.UntilToldAsync(1);

        Assert.That(stage.Rig.Follow.Steps[0], Does.Contain("red jacket"));
    }

    private static string Woman() => FollowRig.InAJacket("red", "waits", "standing", "left", like: null);

    private static async Task<string> Never()
    {
        await Task.Delay(Timeout.InfiniteTimeSpan);
        return "";
    }
}
