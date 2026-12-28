using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using static Nagwag.Packs.Watch.Tests.Photos.Asking.StagedCamera;

namespace Nagwag.Packs.Watch.Tests.Movements.Holding;

/// <summary>A movement's photo that has to wait and ask again: what is told of it, and what quiet does to it.</summary>
public sealed class WaitingMovementTests
{
    /// <summary>
    /// A wait of 8 seconds, a still cut off and a wait of 10 are one photo. It is told by its two stills and not by its
    /// four asks, also when the second still is cut off as well, after which there is no third.
    /// </summary>
    [Test]
    public async Task TwoWaitsAndTwoStills_AreOnePhoto([Values] bool isCutOffAgain)
    {
        await using var rig = new EventPhotosRig();
        var camera = new StagedCamera(rig.Clock);
        camera.Refusals.Enqueue(RefusalWith(ToolRefusal.TooSoon, 8));
        camera.Refusals.Enqueue(RefusalWith(ToolRefusal.StateChanged));
        camera.Refusals.Enqueue(RefusalWith(ToolRefusal.TooSoon, 10));
        if (isCutOffAgain) camera.Refusals.Enqueue(RefusalWith(ToolRefusal.StateChanged));
        rig.Photographer = new EyePhotographer(camera.OpenAsync, PhotoLimits.Default, rig.Clock);

        rig.Move();
        await camera.UntilAsync(() => camera.Asks == 1, "The first ask");
        // The turn may take 8 seconds too, so the wait is known by its count.
        await camera.UntilAsync(() => rig.Clock.CountSet(TimeSpan.FromSeconds(8)) == 2 || rig.Uses.Count > 0,
            "The wait");
        rig.Clock.Advance(TimeSpan.FromSeconds(8));
        await camera.PassAsync(TimeSpan.FromSeconds(10));
        await rig.UntilUsedAsync(1);

        var end = isCutOffAgain ? PhotoEnd.CutOff : PhotoEnd.Opened;
        Assert.That(rig.Uses.Select(use => (use.End, use.Tries)), Is.EqualTo(new[] { (end, 2) }));
        Assert.That(camera.Asks, Is.EqualTo(4));
    }

    /// <summary>
    /// Quiet asked for during a wait means no other ask, no photo and no word of it, whatever it waited for.
    /// </summary>
    [TestCase(ToolRefusal.TooSoon, 7)]
    [TestCase(ToolRefusal.CameraBusy, 1)]
    public async Task QuietDuringAWait_AsksNoMore(ToolRefusal code, int seconds)
    {
        await using var rig = new EventPhotosRig();
        var camera = new StagedCamera(rig.Clock);
        CallToolResult refusal = RefusalWith(code, code is ToolRefusal.TooSoon ? seconds : null);
        camera.Refusals.Enqueue(refusal);
        rig.Photographer = new EyePhotographer(camera.OpenAsync, PhotoLimits.Default, rig.Clock);

        rig.Move();
        await camera.UntilAsync(() => rig.Clock.Runs(TimeSpan.FromSeconds(seconds)) || rig.Uses.Count > 0, "The wait");
        rig.Clock.Advance(TimeSpan.FromSeconds(seconds * 0.4));
        rig.Photos.SetQuiet(true);
        rig.Clock.Advance(TimeSpan.FromSeconds(seconds * 0.6));
        await rig.UntilSaidAsync(1);

        Assert.That(camera.Asks, Is.EqualTo(1));
        Assert.That(rig.Screen.Handed, Is.Empty);
        Assert.That(rig.Uses, Is.Empty);
    }
}
