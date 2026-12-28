using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Tests.Movements.Holding;

/// <summary>While a person asked for quiet no photo opens by itself, and afterwards they do again.</summary>
public sealed class QuietPhotoTests
{
    /// <summary>A movement under quiet never reaches the camera, and the first one after it does.</summary>
    [Test]
    public async Task UnderQuiet_NoPhoto_AndAfterItTheNextOne()
    {
        await using var rig = new EventPhotosRig();
        rig.Photos.SetQuiet(true);
        rig.Photos.SetQuiet(true);
        rig.Move();
        rig.Photos.SetQuiet(false);
        rig.Clock.Advance(TimeSpan.FromSeconds(5));
        var second = rig.Move();
        await rig.UntilUsedAsync(1);

        Assert.That(rig.Uses.Single().MovementAt, Is.EqualTo(second));
        Assert.That(rig.Asked, Is.EqualTo(1));
    }

    /// <summary>
    /// A photo the camera is already at when quiet comes is never shown nor told as used, also when the person listens
    /// again before it arrives. It isn't broken off, or the camera would refuse a photo they ask for themselves.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task APhotoOnItsWay_IsNotShown(bool listensAgain)
    {
        await using var rig = new EventPhotosRig();
        var held = new TaskCompletionSource<EyePhoto>();
        var stopped = false;
        rig.Camera = stop =>
        {
            stop.Register(() => stopped = true);
            return held.Task;
        };
        rig.Move();
        await rig.UntilAsync(() => rig.Asked == 1, "The ask");

        rig.Photos.SetQuiet(true);
        if (listensAgain) rig.Photos.SetQuiet(false);
        Assert.That(stopped, Is.False);
        held.SetResult(EventPhotosRig.APhoto);
        await rig.UntilSaidAsync(1);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Screen.Handed, Is.Empty);
            Assert.That(rig.Uses, Is.Empty);
            Assert.That(rig.Log.Lines.Single().Text, Is.EqualTo("The photo by itself for the movement of " +
                "2027-01-10T18:00:00.000Z: not shown, since quiet was asked for meanwhile."));
        });
    }

    /// <summary>One that still waits for the Eye to open its event never asks the camera once quiet came.</summary>
    [Test]
    public async Task APhotoThatWaitsForItsEvent_IsNotAskedFor()
    {
        await using var rig = new EventPhotosRig();
        rig.MoveWithNoNewEvent();
        await rig.UntilPausedAsync(1);

        rig.Photos.SetQuiet(true);
        rig.OpenAnEvent();
        rig.Clock.Advance(rig.Limits.LookEvery);
        await rig.UntilSaidAsync(1);

        Assert.That(rig.Asked, Is.Zero);
    }
}
