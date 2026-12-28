using Nagwag.Devices.Contract.Health;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Tests.Movements.Holding;

/// <summary>
/// An Eye that wakes breaks off the photo it was asked for, and that photo gets one more try. What the chat keeps of it
/// says how it ended and how often the camera was asked.
/// </summary>
public sealed class SecondTryTests
{
    private const string Photo = "The photo by itself for the movement of 2027-01-10T18:00:00.000Z:";

    /// <summary>
    /// The second try opens the photo, though the event was used by the first one, and the Eye may have opened a newer
    /// one in between. It is told as one photo of two tries.
    /// </summary>
    [Test]
    public async Task APhotoCutOffByTheWaking_IsAskedOnceMore_AndOpens([Values] bool newerEvent)
    {
        await using var rig = new EventPhotosRig();
        rig.Camera = _ =>
        {
            if (rig.Asked != 1) return Task.FromResult(EventPhotosRig.APhoto);
            if (newerEvent) rig.OpenAnEvent();
            throw new PhotoFailedException(PhotoFailure.CutOff);
        };
        var moved = rig.Move();
        await rig.UntilUsedAsync(1);
        await rig.UntilSaidAsync(1);

        Assert.That(rig.Uses, Is.EqualTo(new[] { new PhotoUse(moved, PhotoEnd.Opened, Tries: 2, moved) }));
        Assert.That(rig.Log.Lines.Select(line => line.Text), Is.EqualTo(new[] { $"{Photo} opened." }));
        Assert.That(rig.HealthReads, Is.EqualTo(2));

        // Both events are used by it, so nothing is left for a later movement.
        rig.Clock.Advance(TimeSpan.FromMinutes(5));
        rig.MoveWithNoNewEvent();
        await rig.PassTheLooksAsync();
        await rig.UntilSaidAsync(2);
        Assert.That(rig.Asked, Is.EqualTo(2));
    }

    /// <summary>
    /// Broken off twice is said as that and never as a no, and there is no third try though there is time.
    /// </summary>
    [Test]
    public async Task ASecondCutOff_IsSaid_NotTriedAgain()
    {
        await using var rig = new EventPhotosRig();
        rig.Camera = _ => throw new PhotoFailedException(PhotoFailure.CutOff);
        var moved = rig.Move();
        await rig.UntilUsedAsync(1);
        await rig.UntilSaidAsync(1);

        Assert.That(rig.Uses, Is.EqualTo(new[] { new PhotoUse(moved, PhotoEnd.CutOff, Tries: 2, moved) }));
        Assert.That(rig.Asked, Is.EqualTo(2));
        Assert.That(rig.Log.Lines.Select(line => line.Text),
            Is.EqualTo(new[] { $"{Photo} the camera was asked, but the Eye broke it off since its state changed." }));
    }

    /// <summary>
    /// The Eye is looked at again before the second try. A camera that is a real one by then, another Eye or no answer
    /// means one request alone, and the photo was broken off.
    /// </summary>
    [TestCase("a real camera")]
    [TestCase("another Eye")]
    [TestCase("unread")]
    public async Task BetweenTheTwoTries_TheHealthIsReadAgain(string byThen)
    {
        await using var rig = new EventPhotosRig();
        var then = byThen switch
        {
            "unread" => HealthRead.Unread(new TimeoutException()),
            "another Eye" => EventPhotosRig.HealthWith([DevicePart.CameraModule], EventPhotosRig.AnEvent()),
            _ => EventPhotosRig.HealthWith([DevicePart.HeadPosition], EventPhotosRig.AnEvent())
        };
        rig.Camera = _ =>
        {
            rig.Health = () => Task.FromResult(then);
            throw new PhotoFailedException(PhotoFailure.CutOff);
        };
        var moved = rig.Move();
        await rig.UntilUsedAsync(1);

        Assert.That(rig.Asked, Is.EqualTo(1));
        Assert.That(rig.Uses, Is.EqualTo(new[] { new PhotoUse(moved, PhotoEnd.CutOff, Tries: 1, moved) }));
        if (byThen == "unread") return;

        // Either names other pretend parts than the Eye the chat opened with, so the photos end as at a first look.
        await rig.Photos.AnotherEye.WaitAsync(TimeSpan.FromSeconds(20));
        Assert.That(rig.Log.Lines, Has.Count.EqualTo(2), "what became of the photo, and that another Eye answers");
    }

    /// <summary>
    /// Both tries are one photo to the minute, which runs from the end of the second, broken off again or opened.
    /// </summary>
    [Test]
    public async Task TheRetry_StaysWithinTheMinute([Values] bool opens)
    {
        await using var rig = new EventPhotosRig();
        rig.Camera = _ =>
        {
            rig.Clock.Advance(TimeSpan.FromSeconds(3));
            return opens && rig.Asked == 2
                ? Task.FromResult(EventPhotosRig.APhoto)
                : throw new PhotoFailedException(PhotoFailure.CutOff);
        };
        rig.Move();
        await rig.UntilUsedAsync(1);
        rig.Camera = _ => Task.FromResult(EventPhotosRig.APhoto);

        rig.Clock.Advance(TimeSpan.FromSeconds(59.9));
        rig.Move();
        await rig.UntilAsync(() => !rig.Photos.HasOneWaiting, "The look at the movement that came too soon");
        rig.Clock.Advance(TimeSpan.FromSeconds(0.1));
        var second = rig.Move();
        await rig.UntilUsedAsync(2);

        Assert.That(rig.Uses[1].MovementAt, Is.EqualTo(second));
        Assert.That(rig.Asked, Is.EqualTo(3));
    }
}
