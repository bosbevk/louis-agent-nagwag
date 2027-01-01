using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Beside;

/// <summary>
/// One goes and another comes while the Manager agent hangs, and the reader gives the second the first one's number.
/// Their clothes say who they are.
/// </summary>
public sealed class NewcomerBesideTests
{
    private static readonly TimeSpan Pace = TimeSpan.FromSeconds(5);

    /// <summary>
    /// A woman in a blue jacket walks by, one photo shows nobody, and then one in a red jacket stands at the other
    /// side. She is told of at once as somebody else, in one line, though the reader then calls her orange and nobody
    /// on its list.
    /// </summary>
    [Test]
    public async Task RedAfterBlue_IsToldOf_WhileTheManagerHangs()
    {
        const string past = "walking towards fence";
        const string by = "stands by fence";
        await using var rig = new JudgeRig(WakeLimits.Default with { PhotoEvery = Pace, HandsEvery = TimeSpan.Zero },
            At(0.08));
        var follow = rig.Follow;
        follow.Rig.Watch.Hear(SensorsNow.Notices);
        follow.Show(FollowRig.InAJacket("blue", past, "standing", "left", null, "cannot_tell", "cannot_tell"));
        follow.Rig.Model = (_, stop) => Task.Delay(Timeout.Infinite, stop);
        follow.Rig.Move();
        await follow.Rig.UntilAsync(() => follow.Rig is { Calls.Count: 1, Told.Count: 1 }, "The turn");

        await LookAsync(FollowRig.InAJacket("blue", past, "standing", "middle"), 0.39);
        await LookAsync(FollowRig.InAJacket("blue", past, "standing", "middle"), 0.52);
        await LookAsync(FollowRig.InAJacket("blue", "walking past fence", "walking", "middle"), 0.52);
        await LookAsync(FollowRig.Nobody);
        var before = follow.Steps.Count;
        await LookAsync(FollowRig.InAJacket("red", by, "standing", "right", shoes: "boots"), 0.86);
        await follow.Rig.UntilToldAsync(before + 1);
        await LookAsync(FollowRig.InAJacket("orange", by, "standing", "middle", null, shoes: "boots"), 0.63);
        await LookAsync(FollowRig.InAJacket("orange", by, "standing", "middle", shoes: "boots"), 0.47);
        await LookAsync(FollowRig.InAJacket("red", by, "standing", "middle", 1, "cannot_tell", "cannot_tell"), 0.47);

        var told = follow.Steps.Skip(before).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(told[0],
                Does.StartWith("Somebody else, in a red jacket, is standing").And.Contain("on the right"));
            Assert.That(told, Has.Count.EqualTo(1));
            Assert.That(follow.Rig.Calls, Has.Count.EqualTo(1), "the Manager is still in its one turn");
        });

        // Each look ends before the next begins, or one photo would be passed over for a newer one.
        async Task LookAsync(string reading, params double[] lefts)
        {
            var (photos, looks) = (follow.Story.Photos.ListLast(100).Count, rig.Records.Count);
            rig.Finder.Boxes = [.. lefts.Select(At)];
            follow.Show(reading);
            await follow.PassThePaceAsync(Pace, photos);
            await follow.Rig.UntilAsync(() => rig.Records.Count > looks, $"The reading of photo {photos + 1}");
        }
    }

    /// <summary>What the person finder has of somebody this far from the left.</summary>
    private static SpottedBox At(double left) =>
        JudgeRig.Person with { Area = new ViewArea(left, 0.38, 0.1, 0.5) };
}
