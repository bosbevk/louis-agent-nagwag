using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Closing;

/// <summary>
/// A camera that is still switched on 10 seconds after its program ended can't be closed, and takes no photo. A healthy
/// one stays on for some seconds after each photo, and is never taken for that.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class CameraLeftOnTests
{
    /// <summary>Just too short for a camera that is still on to be wrong.</summary>
    private static readonly TimeSpan NotYet = TimeSpan.FromSeconds(9.9);

    /// <summary>What is left of the 10 seconds after that.</summary>
    private static readonly TimeSpan TheRest = TimeSpan.FromSeconds(0.1);

    /// <summary>
    /// Counted from the end of its own program: a photo comes at 9.9 seconds, and from 10 on nothing does, no photo,
    /// no opening and no trial. It is told once, however often anybody asks.
    /// </summary>
    [Test]
    public async Task StillOn_TenSecondsAfterItsProgram_CantBeClosed([Values] DrivenCamera camera)
    {
        var bench = await FeedBench.RestingAsync(camera);
        bench.Clock.Advance(NotYet);
        bench.LookAtThePower(CameraPowerStatus.On);
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)), "at 9.9 seconds");

        bench.Clock.Advance(TheRest);
        bench.LookAtThePower(CameraPowerStatus.On);

        await AssertCantBeClosedAsync(bench, camera);
        await AssertCantBeClosedAsync(bench, camera);
        Assert.That(bench.Journal.Findings.Count(finding => finding is CameraFinding.StaysOn), Is.EqualTo(1));
    }

    /// <summary>
    /// The device stops before anybody asked the camera anything again. Its stop is the last that can tell that it was
    /// still on, and it does so once.
    /// </summary>
    [Test]
    public async Task StillOn_AsTheDeviceStops_IsToldByTheStop([Values] DrivenCamera camera)
    {
        var bench = await FeedBench.RestingAsync(camera);
        bench.Clock.Advance(NotYet + TheRest);
        bench.LookAtThePower(CameraPowerStatus.On);

        await CameraBench.OutcomeOfAsync(bench.Driver.StopAsync(CancellationToken.None));

        Assert.That(bench.Journal.Findings.Count(finding => finding is CameraFinding.StaysOn), Is.EqualTo(1));
    }

    /// <summary>
    /// The camera was off, and then somebody else had it on. The 10 seconds count from the first look that found it on,
    /// not from its own last program.
    /// </summary>
    [Test]
    public async Task OnAgainAfterItWasOff_CountsFromTheFirstLookThatSaysSo([Values] DrivenCamera camera)
    {
        var bench = await FeedBench.RestingAsync(camera);
        bench.LookAtThePower(CameraPowerStatus.Off);
        bench.Clock.Advance(TimeSpan.FromMinutes(1));
        bench.LookAtThePower(CameraPowerStatus.On);
        bench.Clock.Advance(NotYet);
        bench.LookAtThePower(CameraPowerStatus.On);
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)), "at 9.9 seconds");

        bench.Clock.Advance(TheRest);
        bench.LookAtThePower(CameraPowerStatus.On);

        await AssertCantBeClosedAsync(bench, camera);
    }

    /// <summary>
    /// A photo every 6 seconds for ten minutes keeps a healthy camera switched on all the while. Every photo comes, and
    /// nothing is ever wrong.
    /// </summary>
    [Test]
    public async Task APhotoEverySixSeconds_IsNeverAFault([Values] DrivenCamera camera)
    {
        var bench = await FeedBench.RestingAsync(camera);
        int before = bench.Stills.StillsStarted;
        for (int photo = 0; photo < 100; photo++)
        {
            bench.Clock.Advance(TimeSpan.FromSeconds(6));
            bench.LookAtThePower(CameraPowerStatus.On);

            Assert.That(await bench.OutcomeOfAPhotoAsync(), Is.Null, $"photo {photo + 1}");
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        }

        Assert.That(bench.Stills.StillsStarted, Is.EqualTo(before + 100));
    }

    /// <summary>
    /// A camera that is open is on because its program is there, and so is one whose single photo takes half a minute.
    /// Neither is wrong, during it or in the first look after.
    /// </summary>
    [TestCase(DrivenCamera.ThatCanStayOpen, true)]
    [TestCase(DrivenCamera.ThatCanStayOpen, false)]
    [TestCase(DrivenCamera.OfSingleStills, false)]
    public async Task OnBecauseItsProgramIsThere_IsNoFault(DrivenCamera camera, bool isOpen)
    {
        var bench = await FeedBench.RestingAsync(camera);
        var held = bench.Stills.Hold();
        Task working = isOpen
            ? bench.FinishOpeningAsync(bench.Hardware.OpenAsync(CancellationToken.None), opening: 2)
            : bench.OutcomeOfAPhotoAsync();
        await (isOpen ? working : CameraBench.ReachedAsync(held));
        await LookForHalfAMinuteAsync(bench, isOpen);

        if (isOpen)
            await bench.Hardware.CloseAsync();
        else
            held.Release();
        await working;
        bench.LookAtThePower(CameraPowerStatus.On);

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
    }

    /// <summary>
    /// A look that nobody could read says neither on nor off. An hour of them, from the start or after its last photo,
    /// brings no fault, and an hour with no look at all doesn't either.
    /// </summary>
    [Test]
    public async Task LooksThatCantBeRead_BringNoFault([Values] DrivenCamera camera, [Values] bool isLookedAt)
    {
        var bench = await FeedBench.RestingAsync(camera);
        for (int minute = 0; minute < 60; minute++)
        {
            bench.Clock.Advance(TimeSpan.FromMinutes(1));
            if (isLookedAt) bench.LookAtThePower(CameraPowerStatus.NotKnown);
        }

        Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        Assert.That(await bench.OutcomeOfAPhotoAsync(), Is.Null);
    }

    /// <summary>Looks at a camera that is on every 5 seconds for half a minute, with pictures if it is open.</summary>
    private static async Task LookForHalfAMinuteAsync(FeedBench bench, bool isOpen)
    {
        var apart = TimeSpan.FromSeconds(5);
        for (int look = 0; look < 6; look++)
        {
            if (isOpen)
                await bench.RunOnAsync(apart);
            else
                bench.Clock.Advance(apart);
            bench.LookAtThePower(CameraPowerStatus.On);
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        }
    }

    /// <summary>
    /// Checks that the camera is down for that reason and that whatever is asked of it starts nothing. Only one that
    /// can stay open is asked to open.
    /// </summary>
    private static async Task AssertCantBeClosedAsync(FeedBench bench, DrivenCamera camera)
    {
        var before = bench.Started;
        var photo = await bench.OutcomeOfAPhotoAsync();
        var scene = await CameraBench.OutcomeOfAsync(bench.Driver.ReadSceneLightAsync(CancellationToken.None));
        if (camera is DrivenCamera.ThatCanStayOpen)
            Assert.That(await CameraBench.OutcomeOfAsync(bench.Hardware.OpenAsync(CancellationToken.None)),
                CameraBench.FailedAsTheModule(PartReason.CannotClose), "an opening");
        var trial = await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(trial, Is.Null);
            Assert.That(await bench.ModuleAsync(), Is.EqualTo(
                new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.CannotClose)));
            Assert.That(photo, CameraBench.FailedAsTheModule(PartReason.CannotClose));
            Assert.That(scene, CameraBench.FailedAsTheModule(PartReason.CannotClose));
            Assert.That(bench.Started, Is.EqualTo(before));
        });
    }
}
