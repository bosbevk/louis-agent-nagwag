using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Closing;

/// <summary>
/// Somebody else's program at a camera that can stay open. It is looked for every 30 seconds, nothing is started beside
/// it, and once it has gone one trial photo brings the camera back, also on a start that never proved it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class SomebodyElsesProgramTests
{
    /// <summary>How far apart the rounds of the watch over the camera's power are.</summary>
    private const int SecondsApart = 10;

    /// <summary>A program that uses the camera.</summary>
    private static readonly CaptureFailedException InUse = new(CameraCause.HeldElsewhere)
    {
        Program = new SeenProgram("somebody-elses", 4711, 48_000_000, 48_000_000)
    };

    /// <summary>A program that can't end any more.</summary>
    private static readonly CaptureFailedException Stuck = new(CameraCause.Unreapable)
    {
        Program = new SeenProgram("somebody-elses", 4711, 0, 0)
    };

    /// <summary>
    /// A stuck program was there at the start and goes after three minutes. Once the camera is seen off too, one trial
    /// photo makes it well.
    /// </summary>
    [Test]
    public async Task StuckAtTheStart_ThenGoneAndOff_IsBackByOnePhoto()
    {
        var bench = await StartedBesideAsync(Stuck);
        await WatchAsync(bench, TimeSpan.FromMinutes(3), CameraPowerStatus.On);
        LetItGo(bench);

        await WatchAsync(bench, TimeSpan.FromMinutes(2), CameraPowerStatus.Off);

        await AssertModuleAsync(bench, PartHealth.Ok(DevicePart.CameraModule), openings: 2);
    }

    /// <summary>
    /// A stuck program that has gone is not enough while the camera stays on, or while nobody can tell: nothing is
    /// started.
    /// </summary>
    [Test]
    public async Task StuckAtTheStart_ThenGoneButNotSeenOff_StaysDown(
        [Values(CameraPowerStatus.On, CameraPowerStatus.NotKnown)] CameraPowerStatus power)
    {
        var bench = await StartedBesideAsync(Stuck);
        await WatchAsync(bench, TimeSpan.FromMinutes(3), power);
        LetItGo(bench);

        await WatchAsync(bench, TimeSpan.FromMinutes(5), power);

        await AssertModuleAsync(bench, Down(PartReason.CannotClose), openings: 1);
    }

    /// <summary>While a program uses the camera it is looked for every 30 seconds, and nothing is started.</summary>
    [Test]
    public async Task InUse_IsLookedForEveryHalfMinute()
    {
        var bench = await StartedBesideAsync(InUse);

        await WatchAsync(bench, TimeSpan.FromMinutes(5), CameraPowerStatus.Off);

        await AssertModuleAsync(bench, Down(PartReason.InUse), openings: 1);
        Assert.That(bench.WatchedStills.Searches, Is.EqualTo(10));
    }

    /// <summary>
    /// The looks go on while the heat allows no photo. From the look that finds the program gone the camera is only too
    /// warm, and nothing is started.
    /// </summary>
    [Test]
    public async Task InUseWhileTooWarm_IsLookedFor_AndOnlyThePhotoWaits()
    {
        var bench = await StartedBesideAsync(InUse);
        bench.Pi.Say(75);
        await WatchAsync(bench, TimeSpan.FromMinutes(1), CameraPowerStatus.Off);
        await AssertModuleAsync(bench, Down(PartReason.InUse), openings: 1);

        LetItGo(bench);
        var trials = await WatchAsync(bench, TimeSpan.FromSeconds(31), CameraPowerStatus.Off);
        await AssertModuleAsync(bench, Down(PartReason.Overheated), openings: 1);
        Assert.That(trials, Is.EqualTo(new Exception?[] { null }), "the one trial asked for a photo");
    }

    /// <summary>
    /// The program has gone, but the photos after it fail for an hour. The camera is tried every 30 seconds all that
    /// time, and the first one that works brings it back.
    /// </summary>
    [Test]
    public async Task InUseAtTheStart_ThenPhotosThatFail_IsTriedUntilOneWorks()
    {
        var bench = await StartedBesideAsync(InUse);
        bench.Stills.SetAnotherProgram(null);
        bench.Port.FailOpenings(new CaptureFailedException(CameraCause.JpegInvalid));

        await WatchAsync(bench, TimeSpan.FromHours(1), CameraPowerStatus.Off);
        await AssertModuleAsync(bench, Down(PartReason.BadReadings), openings: 121);

        LetItGo(bench);
        await WatchAsync(bench, TimeSpan.FromMinutes(1), CameraPowerStatus.Off);
        await AssertModuleAsync(bench, PartHealth.Ok(DevicePart.CameraModule), openings: 122);
    }

    /// <summary>
    /// At rest, somebody else's program runs for a minute and keeps the camera on. It is in use until one trial photo
    /// after that program, and is never taken for a camera that can't be closed.
    /// </summary>
    [Test]
    public async Task AtRest_AProgramThatRunsAMinute_IsAnswered_AndOnePhotoBringsTheCameraBack()
    {
        var bench = await RestingAndOffAsync();
        bench.Stills.SetAnotherProgram(InUse);
        await WatchAsync(bench, TimeSpan.FromMinutes(1), CameraPowerStatus.On);
        await AssertModuleAsync(bench, Down(PartReason.InUse), openings: 1);
        Assert.That(await bench.OutcomeOfAPhotoAsync(), CameraBench.FailedAsTheModule(PartReason.InUse));

        bench.Stills.SetAnotherProgram(null);
        bench.LookAtThePower(CameraPowerStatus.On);
        await AssertModuleAsync(bench, Down(PartReason.InUse), openings: 1);
        await WatchAsync(bench, TimeSpan.FromMinutes(1), CameraPowerStatus.Off);

        await AssertModuleAsync(bench, PartHealth.Ok(DevicePart.CameraModule), openings: 2);
        Assert.That(bench.Journal.Findings,
            Is.EqualTo(new[] { CameraFinding.AnotherProgram, CameraFinding.ModuleProvedAgain }));
    }

    /// <summary>
    /// A program that ended a second before a round leaves the camera on in it and off in the next. Nothing is said and
    /// nothing tried, whether or not this start ever opened the camera.
    /// </summary>
    [Test]
    public async Task AProgramThatJustEnded_LeavesNothingToSay([Values] bool wasEverOpened)
    {
        var bench = wasEverOpened ? await RestingAndOffAsync() : new FeedBench();
        var before = await bench.ModuleAsync();
        int notes = bench.Journal.Notes.Count;
        int openings = bench.Port.Openings;

        bench.LookAtThePower(CameraPowerStatus.On);
        await AssertModuleAsync(bench, before, openings);
        await WatchAsync(bench, TimeSpan.FromMinutes(2), CameraPowerStatus.Off);

        await AssertModuleAsync(bench, before, openings);
        Assert.That(bench.Journal.Notes, Has.Count.EqualTo(notes));
    }

    /// <summary>A camera still on in the next round, 10 seconds later, can't be closed from that round on.</summary>
    [Test]
    public async Task OnInTwoRoundsWithNobodyThere_CantBeClosed()
    {
        var bench = await RestingAndOffAsync();
        bench.LookAtThePower(CameraPowerStatus.On);
        await AssertModuleAsync(bench, PartHealth.Ok(DevicePart.CameraModule), openings: 1);

        bench.Clock.Advance(TimeSpan.FromSeconds(SecondsApart));
        bench.LookAtThePower(CameraPowerStatus.On);

        await AssertModuleAsync(bench, Down(PartReason.CannotClose), openings: 1);
    }

    /// <summary>
    /// A stuck program that a round finds keeps the camera from being closed as long as it is there, also once the
    /// camera is seen off.
    /// </summary>
    [Test]
    public async Task AtRest_AStuckProgram_HoldsTheCameraUntilItHasGone()
    {
        var bench = await RestingAndOffAsync();
        bench.Stills.SetAnotherProgram(Stuck);
        bench.LookAtThePower(CameraPowerStatus.On);
        await AssertModuleAsync(bench, Down(PartReason.CannotClose), openings: 1);

        await WatchAsync(bench, TimeSpan.FromMinutes(2), CameraPowerStatus.Off);
        await AssertModuleAsync(bench, Down(PartReason.CannotClose), openings: 1);

        bench.Stills.SetAnotherProgram(null);
        await WatchAsync(bench, TimeSpan.FromMinutes(2), CameraPowerStatus.Off);
        await AssertModuleAsync(bench, PartHealth.Ok(DevicePart.CameraModule), openings: 2);
    }

    /// <summary>
    /// The camera's own open program is on the same list, and is never taken for somebody else's.
    /// </summary>
    [Test]
    public async Task ItsOwnOpenProgram_IsNobodyElses()
    {
        var (bench, _) = await FeedBench.QualifiedAsync();
        bench.Stills.SetAnotherProgram(InUse);

        bench.LookAtThePower(CameraPowerStatus.On);

        await AssertModuleAsync(bench, PartHealth.Ok(DevicePart.CameraModule), openings: 1);
    }

    /// <summary>A camera whose start found this program in the way, with nothing started for a photo.</summary>
    private static async Task<FeedBench> StartedBesideAsync(CaptureFailedException found)
    {
        var bench = new FeedBench();
        bench.Port.FailOpenings(found);
        bench.Stills.SetAnotherProgram(found);
        var outcome = await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None));
        Assert.That(outcome, CameraBench.FailedAsTheModule(found.Reason));
        return bench;
    }

    /// <summary>A camera that proved itself, was seen off and has rested for a minute since.</summary>
    private static async Task<FeedBench> RestingAndOffAsync()
    {
        var bench = await FeedBench.RestingAsync();
        bench.LookAtThePower(CameraPowerStatus.Off);
        bench.Clock.Advance(TimeSpan.FromMinutes(1));
        return bench;
    }

    /// <summary>The program in the way is gone, so an opening works again.</summary>
    private static void LetItGo(FeedBench bench)
    {
        bench.Port.FailOpenings(null);
        bench.Stills.SetAnotherProgram(null);
    }

    /// <summary>
    /// Lets this much time pass as the device does: it asks every second whether a trial is due and takes it, and looks
    /// at the camera's power every round, which says this each time. Gives what each trial threw, or none.
    /// </summary>
    private static async Task<IReadOnlyList<Exception?>> WatchAsync(FeedBench bench, TimeSpan time,
        CameraPowerStatus power)
    {
        var trials = new List<Exception?>();
        for (int second = 1; second <= time.TotalSeconds; second++)
        {
            bench.Clock.Advance(TimeSpan.FromSeconds(1));
            if (second % SecondsApart == 0) bench.LookAtThePower(power);
            if (!bench.Driver.IsTrialDue) continue;

            var trial = bench.Driver.TakeTrialAsync(CancellationToken.None);
            if (!trial.IsCompleted) await bench.SendPicturesUntilAsync(trial);
            trials.Add(await CameraBench.OutcomeOfAsync(trial));
        }

        return trials;
    }

    /// <summary>The module down, for this reason.</summary>
    private static PartHealth Down(PartReason reason) =>
        new(DevicePart.CameraModule, PartCondition.Unavailable, reason);

    /// <summary>
    /// Checks what the driver says of the module, how many openings were begun until now and that no single still was.
    /// </summary>
    private static async Task AssertModuleAsync(FeedBench bench, PartHealth expected, int openings)
    {
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(expected));
        Assert.That((bench.Port.Openings, bench.Stills.StillsStarted), Is.EqualTo((openings, 0)));
    }
}
