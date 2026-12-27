using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Cooling;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;
using Nagwag.Devices.Drivers.Tests.Camera.Pace;

namespace Nagwag.Devices.Drivers.Tests.Camera.Watching.Broken;

/// <summary>
/// A camera that was broken when the device started is tried for as long as it is broken, with nobody starting it
/// again, and less often while nothing says how warm it gets. The log tells each kind of trouble once until a photo has
/// come back, and no kind stays unsaid.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: what Nagwag may do alone</seealso>
public sealed class BrokenCameraTests
{
    /// <summary>What a camera whose photos fail says of itself.</summary>
    private static readonly PartHealth Broken =
        new(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.HardwareFault);

    /// <summary>
    /// For an hour every photo fails the same way: one try every 30 seconds, and one line in all. Once it is mended the
    /// next try brings the camera back, and that is told once too. When it breaks again, that is news.
    /// </summary>
    [Test]
    public async Task ABrokenCamera_IsTriedForAnHour_AndToldOnce()
    {
        var bench = await FailedAtTheStartAsync(CameraCause.ExitFailed);

        var tries = await StoppedCamera.WatchAsync(bench, TimeSpan.FromHours(1));
        var toldWhileBroken = bench.Journal.Findings;
        bench.Stills.Mend();
        var back = await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(2));
        var asItCameBack = await bench.ModuleAsync();
        bench.Stills.Fail(CameraCause.ExitFailed);
        await bench.OutcomeOfAPhotoAsync();

        var everyHalfMinute = Enumerable.Range(1, 120).Select(number => number * CameraModuleState.FailureHoldOff);
        Assert.That(tries, Is.EqualTo(everyHalfMinute));
        Assert.That(toldWhileBroken, Is.EqualTo(new[] { CameraFinding.StillFailed }));
        Assert.That(back, Is.EqualTo(new[] { CameraModuleState.FailureHoldOff }));
        Assert.That(asItCameBack, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        Assert.That(bench.Journal.Findings, Is.EqualTo(new[]
        {
            CameraFinding.StillFailed, CameraFinding.ModuleProvedAgain, CameraFinding.StillFailed
        }));
    }

    /// <summary>
    /// Its photos fail one way, then another, then the first way again, and at last its program can't be ended. Each
    /// new cause is told, the camera that can't be closed too, and the one that was told already isn't.
    /// </summary>
    [Test]
    public async Task ACauseThatIsNew_IsToldAmongTheTries()
    {
        var bench = await FailedAtTheStartAsync(CameraCause.ExitFailed);

        CameraCause[] next = [CameraCause.TimedOut, CameraCause.ExitFailed, CameraCause.Unreapable];
        foreach (var cause in next)
        {
            bench.Stills.Fail(cause);
            Assert.That(await StoppedCamera.WatchAsync(bench, CameraModuleState.FailureHoldOff),
                Is.EqualTo(new[] { CameraModuleState.FailureHoldOff }), $"the try that ends as {cause}");
        }

        Assert.That(CausesTold(bench),
            Is.EqualTo(new[] { CameraCause.ExitFailed, CameraCause.TimedOut, CameraCause.Unreapable }));
    }

    /// <summary>
    /// Somebody else's program comes, goes and comes back at a camera that never gives a photo. It is told both times.
    /// </summary>
    [Test]
    public async Task AProgramThatComesBack_IsToldAgain_ThoughNoPhotoCameBetween()
    {
        var bench = await FailedAtTheStartAsync(CameraCause.ExitFailed);
        var inUse = new CaptureFailedException(CameraCause.HeldElsewhere)
        {
            Program = new SeenProgram("somebody-elses", 4711, 48_000_000, 48_000_000)
        };

        CaptureFailedException?[] looks = [inUse, inUse, null, inUse];
        foreach (var found in looks)
        {
            bench.Stills.SetAnotherProgram(found);
            await StoppedCamera.WatchAsync(bench, CameraModuleState.FailureHoldOff);
        }

        Assert.That(bench.Journal.Findings, Is.EqualTo(new[]
        {
            CameraFinding.StillFailed, CameraFinding.AnotherProgram, CameraFinding.AnotherProgram
        }));
    }

    /// <summary>
    /// After a start that failed, nobody can read who is at the camera. Each trial ends there, with no photo, and three
    /// of them say so once.
    /// </summary>
    [Test]
    public async Task ALookThatCantBeRead_IsToldOnce()
    {
        var bench = await FailedAtTheStartAsync(CameraCause.ExitFailed);
        bench.Stills.SetAnotherProgram(new CaptureFailedException(CameraCause.ReadFailed));

        for (var trial = 1; trial <= 3; trial++)
        {
            bench.Clock.Advance(CameraModuleState.FailureHoldOff);
            Assert.That(bench.Driver.IsTrialDue, Is.True, $"trial {trial} is due");
            await CameraBench.OutcomeOfAsync(bench.Driver.TakeTrialAsync(CancellationToken.None));
        }

        Assert.That(CausesTold(bench), Is.EqualTo(new[] { CameraCause.ExitFailed, CameraCause.ReadFailed }));
        Assert.That(bench.Stills.StillsStarted, Is.EqualTo(1), "the start's own photo");
    }

    /// <summary>
    /// The start's photo fails, and so do the tries after it, each once the camera had said that it was at 50. So it is
    /// stopped for its heat: nothing for ten minutes of rest, then one photo, and nothing again.
    /// </summary>
    [Test]
    public async Task ItsFailedPhotoSaid50_AndTheNextTryWaitsForItsRest()
    {
        var bench = await FailedAtTheStartAsync(CameraCause.ExitFailed, HeatLimits.Highest.Camera.Stop);

        var tries = await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(11));

        Assert.That(tries, Is.EqualTo(new[] { StoppedCamera.Round + StoppedCamera.Rest }));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(StoppedCamera.Overheated));
    }

    /// <summary>
    /// The Pi can't be read either, and no photo ever says how warm the camera is. After the second one, tries come
    /// only once the camera has been seen off for ten minutes, for an hour, and its health keeps its reason. A start's
    /// own program that wouldn't end counts as one, since the camera was on.
    /// </summary>
    [TestCase(CameraCause.ExitFailed, 30, 640, 1250, 1860, 2470, 3080)]
    [TestCase(CameraCause.Unreapable, 39, 640, 1250, 1860, 2470, 3080)]
    public async Task BesideASilentPi_ABrokenCamera_IsTriedEveryTenMinutes(CameraCause atTheStart, params int[] seconds)
    {
        var bench = await FailedAtTheStartAsync(atTheStart);
        bench.Pi.StopAnswering();
        bench.Stills.Mend();
        bench.Stills.Fail(CameraCause.ExitFailed);

        var tries = await StoppedCamera.WatchAsync(bench, TimeSpan.FromHours(1));

        Assert.That(tries, Is.EqualTo(seconds.Select(second => TimeSpan.FromSeconds(second))));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(Broken));

        // A trial that was let in just before the Pi fell silent asks once more, and hears of a camera that is down.
        var standing = CameraStanding.ReadFrom(bench.Stills, bench.Heat);
        Assert.That(standing.ThrowIfItMayTakeNoStill, Throws.Exception.TypeOf<PartFailedException>()
            .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.HeatUnread));
    }

    /// <summary>
    /// That camera is mended while its tries are held back. It comes back by one photo: at once when the Pi can be read
    /// again, and after its ten minutes when the Pi stays silent. Nobody starts it again for either.
    /// </summary>
    [Test]
    public async Task BesideASilentPi_AMendedCamera_ComesBack([Values] bool isThePiReadAgain)
    {
        var bench = await FailedAtTheStartAsync(CameraCause.ExitFailed);
        bench.Pi.StopAnswering();
        var twoMinutes = TimeSpan.FromMinutes(2);
        await StoppedCamera.WatchAsync(bench, twoMinutes);

        bench.Stills.Mend();
        if (isThePiReadAgain) bench.Pi.Say(40);
        var back = await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(12));

        // It was first seen off 40 seconds after the start, and its ten minutes count from there.
        var onceRested = TimeSpan.FromSeconds(40) + StoppedCamera.Rest - twoMinutes;
        Assert.That(back, Is.EqualTo(new[] { isThePiReadAgain ? TimeSpan.FromSeconds(1) : onceRested }));
        Assert.That(await bench.ModuleAsync(), Is.EqualTo(SlowedPhotos.Degraded(PartReason.HeatUnread)));
    }

    /// <summary>
    /// Nobody can tell whether the camera is off either, so its ten minutes never begin and it stays down. As soon as
    /// the Pi or the camera's power can be read again it comes back, by itself.
    /// </summary>
    [Test]
    public async Task BesideASilentPi_ACameraNobodySeesOff_WaitsForEitherToBeRead([Values] bool isThePiReadAgain)
    {
        var bench = await FailedAtTheStartAsync(CameraCause.ExitFailed);
        bench.Pi.StopAnswering();
        var unseen = await StoppedCamera.WatchAsync(bench, TimeSpan.FromHours(1), CameraPowerStatus.NotKnown);

        bench.Stills.Mend();
        if (isThePiReadAgain) bench.Pi.Say(40);
        var back = await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(12),
            isThePiReadAgain ? CameraPowerStatus.NotKnown : CameraPowerStatus.Off);

        Assert.That(unseen, Is.EqualTo(new[] { CameraModuleState.FailureHoldOff }), "while neither can be read");
        Assert.That(back, Is.EqualTo(new[]
        {
            isThePiReadAgain ? TimeSpan.FromSeconds(1) : StoppedCamera.Round + StoppedCamera.Rest
        }));
    }

    /// <summary>
    /// The Pi is read once more, five seconds after a try, and falls silent again. Only while that number counts does a
    /// try come after 30 seconds. The photos that said nothing before it aren't forgotten, so the next one waits its
    /// ten minutes.
    /// </summary>
    [Test]
    public async Task ThePiReadOnce_GivesThePaceBack_OnlyWhileItsNumberCounts()
    {
        var bench = await FailedAtTheStartAsync(CameraCause.ExitFailed);
        bench.Pi.StopAnswering();
        var before = await StoppedCamera.WatchAsync(bench, TimeSpan.FromSeconds(645));
        Assert.That(before[^1], Is.EqualTo(TimeSpan.FromSeconds(640)), "the last try before it");

        bench.Pi.Say(40);
        bench.Pi.StopAnswering();
        var tries = await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(12));

        // The first is 30 seconds after the last one, and the look five seconds after it finds the camera off.
        var firstSeenOff = TimeSpan.FromSeconds(30);
        Assert.That(tries, Is.EqualTo(new[] { TimeSpan.FromSeconds(25), firstSeenOff + StoppedCamera.Rest }));
    }

    /// <summary>
    /// A camera that worked breaks on somebody's photo, with the Pi silent. That photo is the first of the two that
    /// said nothing, so one try follows it, and the next waits ten minutes.
    /// </summary>
    [Test]
    public async Task BesideASilentPi_SomebodysFailedPhoto_CountsAsATryDoes()
    {
        var bench = await FeedBench.RestingAsync(DrivenCamera.OfSingleStills);
        bench.Pi.StopAnswering();
        bench.Stills.Fail(CameraCause.ExitFailed);
        await bench.OutcomeOfAPhotoAsync();

        var tries = await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(12));

        Assert.That(tries, Is.EqualTo(new[] { TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(640) }));
    }

    /// <summary>
    /// After a start whose photo said nothing, the next one says 40, whether it fails or comes whole. The count begins
    /// anew there, so it takes two more silent ones before the tries are held back.
    /// </summary>
    [Test]
    public async Task BesideASilentPi_APhotoThatSaysItsNumber_BeginsTheCountAnew([Values] bool comesWhole)
    {
        var bench = await FailedAtTheStartAsync(CameraCause.ExitFailed);
        bench.Pi.StopAnswering();
        if (comesWhole) bench.Stills.Mend();
        else bench.Stills.Fail(CameraCause.ExitFailed, 40);
        await StoppedCamera.WatchAsync(bench, CameraModuleState.FailureHoldOff);

        // Ten seconds on somebody asks for a photo. Only a camera that came back takes it, and it is the first silent
        // one since. The other's first is its next try.
        bench.Stills.Fail(CameraCause.ExitFailed);
        await StoppedCamera.WatchAsync(bench, HeatLimits.RestBetweenSlowedPhotos);
        await bench.OutcomeOfAPhotoAsync();
        var tries = await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(3));

        int[] seconds = comesWhole ? [30] : [20, 50];
        Assert.That(tries, Is.EqualTo(seconds.Select(second => TimeSpan.FromSeconds(second))));
    }

    /// <summary>
    /// The watch over the camera's heat gets stuck, so nobody would see the camera go on again and its rest counts for
    /// nothing. The next try comes once the watch goes round again.
    /// </summary>
    [Test]
    public async Task BesideASilentPi_ARestNobodyWatches_BringsNoTry()
    {
        var bench = await FailedAtTheStartAsync(CameraCause.ExitFailed);
        bench.Pi.StopAnswering();
        bench.Pi.GetStuck(StuckRound.BeforeItsReading);
        var unwatched = await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(20));

        bench.Pi.ComeLoose();
        var watched = await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(1));

        Assert.That(unwatched, Is.EqualTo(new[] { CameraModuleState.FailureHoldOff }));
        Assert.That(watched, Is.EqualTo(new[] { TimeSpan.FromSeconds(1) }));
    }

    /// <summary>
    /// With the Pi silent too, these failures still leave a try every 30 seconds: the camera was never on, since its
    /// program couldn't start or somebody else had it, or it did say how warm it was.
    /// </summary>
    [TestCase(CameraCause.StartFailed, null)]
    [TestCase(CameraCause.HeldElsewhere, null)]
    [TestCase(CameraCause.ExitFailed, 40)]
    public async Task BesideASilentPi_TheseTriesKeepTheirPace(CameraCause cause, double? celsius)
    {
        var bench = await FailedAtTheStartAsync(cause, celsius);
        bench.Pi.StopAnswering();

        var tries = await StoppedCamera.WatchAsync(bench, TimeSpan.FromMinutes(10));

        var everyHalfMinute = Enumerable.Range(1, 20).Select(number => number * CameraModuleState.FailureHoldOff);
        Assert.That(tries, Is.EqualTo(everyHalfMinute));
    }

    /// <summary>
    /// A camera of single stills whose start just failed on its photo for this cause, saying this of its warmth or
    /// nothing, and whose photos go on failing so.
    /// </summary>
    private static async Task<FeedBench> FailedAtTheStartAsync(CameraCause cause, double? celsius = null)
    {
        var bench = new FeedBench(DrivenCamera.OfSingleStills);
        bench.Stills.Fail(cause, celsius);
        var start = await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None));
        Assert.That(start, CameraBench.FailedAsTheModule(new CaptureFailedException(cause).Reason), "the start");
        return bench;
    }

    /// <summary>The cause of each failed still that was told, in order.</summary>
    private static IReadOnlyList<CameraCause?> CausesTold(FeedBench bench) =>
    [
        .. bench.Journal.Notes.Where(note => note.Finding is CameraFinding.StillFailed)
            .Select(note => note.Failure?.Cause)
    ];
}
