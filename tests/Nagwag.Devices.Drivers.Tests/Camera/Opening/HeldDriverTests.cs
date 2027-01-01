using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Testing.Camera.Opening;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;
using Nagwag.Devices.Drivers.Tests.Camera.Feed.Bench;

namespace Nagwag.Devices.Drivers.Tests.Camera.Opening;

/// <summary>
/// What only the driver of an open camera can show: one program whatever is asked, every end told when that program is
/// gone, one that won't go told as a fault, and a lost camera shut until a trial.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeldDriverTests
{
    /// <summary>How long real time is given for something the test has already decided to happen.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>A camera that only takes single stills can't be held open, says so and takes nothing.</summary>
    [Test]
    public async Task OverSingleStills_ItCantStayOpen()
    {
        var bench = await FeedBench.RestingAsync(DrivenCamera.OfSingleStills);
        int before = bench.Stills.StillsStarted;

        var until = SteadyMoment.After(TimeSpan.FromHours(1), bench.Clock);
        var refused = await CameraBench.OutcomeOfAsync(bench.Driver.OpenAsync(until, CancellationToken.None));

        Assert.That(bench.Driver.CanStayOpen, Is.False);
        Assert.That(refused, Is.TypeOf<NotSupportedException>());
        Assert.That(bench.Stills.StillsStarted, Is.EqualTo(before));
    }

    /// <summary>A closing may take longer than the camera's own ending of its program.</summary>
    [Test]
    public void TheLongestClosing_FitsTheDriversOwnEnding() =>
        Assert.That(OpenCameraLimits.LongestClosing, Is.GreaterThan(RpicamLimits.Provisional.LongestEnding));

    /// <summary>After a hold the camera rests 5 seconds, by Louis's decision of 1 January 2027.</summary>
    [Test]
    public void TheRestAfterAHold_IsFiveSeconds() =>
        Assert.That(OpenCameraLimits.RestAfterAHold, Is.EqualTo(TimeSpan.FromSeconds(5)));

    /// <summary>After a failure it rests 30 seconds, which the shorter rest after a hold doesn't change.</summary>
    [Test]
    public void TheRestAfterAFailure_IsARuleOfItsOwn() =>
        Assert.That(CameraModuleState.FailureHoldOff, Is.EqualTo(TimeSpan.FromSeconds(30)));

    /// <summary>
    /// Opened and closed again and again with only the rest between, past many looks at its heat and its power. No
    /// closing is taken for a failure, and each program is gone before the next one begins.
    /// </summary>
    [Test]
    public async Task ClosedAndOpenedAgainAfterEachRest_NothingIsTakenForAFailure()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();

        for (int round = 1; round <= 6; round++)
        {
            var held = await OpenAsync(rig);
            var end = await held.LetGoAsync(LetGoWhy.Asked).WaitAsync(Patience);
            Assert.That((end.By, rig.IsProgramThere), Is.EqualTo((OpenCameraEndedBy.Asked, false)));
            Assert.That((await rig.Bench.ModuleAsync()).Condition, Is.EqualTo(PartCondition.Ok));
            rig.Rest(OpenCameraLimits.RestAfterAHold);
        }

        await rig.Bench.Driver.NotesWritten.WaitAsync(Patience);
        Assert.That(rig.Bench.Journal.Findings, Is.All.EqualTo(CameraFinding.Opened));
        Assert.That((rig.Openings, rig.Bench.Port.MostPrograms), Is.EqualTo((6, 1)));
    }

    /// <summary>
    /// A closing that takes longer than the rest. Nothing is opened while the program is there, and the rest counts
    /// only from when it is gone.
    /// </summary>
    [Test]
    public async Task ASlowClosing_IsOver_BeforeTheRestBegins()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);
        rig.Bench.Port.HoldClosings();

        var lettingGo = held.LetGoAsync(LetGoWhy.Asked);
        await FeedBench.AssertComesAsync(rig.Bench.Port.ClosingReached, "it never began to close");
        rig.Rest(OpenCameraLimits.RestAfterAHold + TimeSpan.FromSeconds(1));
        var whileItCloses = await CameraBench.OutcomeOfAsync(rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None));
        rig.Bench.Port.LetClosingsGo();
        var end = await lettingGo.WaitAsync(Patience);
        var atOnce = await CameraBench.OutcomeOfAsync(rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None));

        Assert.That(whileItCloses, Is.TypeOf<InvalidOperationException>());
        Assert.That(end.By, Is.EqualTo(OpenCameraEndedBy.Asked));
        Assert.That(atOnce, Is.TypeOf<CameraHeldBackException>()
            .With.Property(nameof(CameraHeldBackException.Left)).EqualTo(OpenCameraLimits.RestAfterAHold));
        Assert.That((rig.Openings, rig.Bench.Port.MostPrograms), Is.EqualTo((1, 1)));
    }

    /// <summary>
    /// For a minute photos are asked for all the time, several at once, and once a second somebody asks to open it.
    /// Every photo comes from the one program there is, and no single still is started.
    /// </summary>
    [Test]
    public async Task WhateverIsAskedMeanwhile_ThereIsOneProgram()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);
        int stills = rig.Bench.Stills.StillsStarted;

        for (int second = 0; second < 60; second++)
        {
            Task<Exception?>[] photos = [rig.Bench.OutcomeOfAPhotoAsync(), rig.Bench.OutcomeOfAPhotoAsync()];
            var another = await CameraBench.OutcomeOfAsync(rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None));
            Assert.That(another, Is.TypeOf<InvalidOperationException>());
            for (int sent = 0; sent < 2; sent++)
            {
                held.HoldOn(rig.FarOff);
                await rig.SendNextAsync();
            }

            Assert.That(await Task.WhenAll(photos).WaitAsync(Patience), Is.All.Null);
        }

        Assert.That((rig.Openings, rig.Bench.Port.MostPrograms, rig.Bench.Port.MostReads), Is.EqualTo((1, 1, 1)));
        Assert.That(rig.Bench.Stills.StillsStarted, Is.EqualTo(stills));
    }

    /// <summary>
    /// The rest after a hold holds back only the next opening. A photo asked for meanwhile is taken as a single still.
    /// </summary>
    [Test]
    public async Task WhileItRestsAfterAHold_ASinglePhotoIsTaken()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);
        await held.LetGoAsync(LetGoWhy.Asked).WaitAsync(Patience);
        int stills = rig.Bench.Stills.StillsStarted;

        var photo = await rig.Bench.OutcomeOfAPhotoAsync();

        Assert.That(photo, Is.Null);
        Assert.That((rig.Bench.Stills.StillsStarted, rig.Openings), Is.EqualTo((stills + 1, 1)));
    }

    /// <summary>The device stops. The hold ends as stopped, its program is gone, and nothing opens it again.</summary>
    [Test]
    public async Task ADriverThatStops_EndsTheHold()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);

        await rig.Bench.Driver.StopAsync(CancellationToken.None).WaitAsync(Patience);
        var end = await held.Ended.WaitAsync(Patience);
        bool isThere = rig.IsProgramThere;
        rig.Rest(OpenCameraLimits.RestAfterAHold);
        var again = await CameraBench.OutcomeOfAsync(rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None));

        Assert.That(end, Is.EqualTo(new OpenCameraEnd(OpenCameraEndedBy.Stopped)));
        Assert.That(again, Is.Not.Null);
        Assert.That((isThere, rig.Openings), Is.EqualTo((false, 1)));
    }

    /// <summary>The device stops before the first picture. Whoever opens it hears so, and no program is left.</summary>
    [Test]
    public async Task ADriverThatStopsWhileItOpens_LeavesNothingOpen()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var opening = rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None);
        await rig.Bench.FeedAsync(2);

        await rig.Bench.Driver.StopAsync(CancellationToken.None).WaitAsync(Patience);

        Assert.That(await CameraBench.OutcomeOfAsync(opening), Is.Not.Null);
        Assert.That(rig.IsProgramThere, Is.False);
    }

    /// <summary>
    /// Its program won't end. Letting go says so and never that it is closed, and no other program is started beside
    /// it, however long after.
    /// </summary>
    [Test]
    public async Task AProgramThatWontGo_IsToldAsAFault_AndNothingIsOpenedBesideIt()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);
        (await rig.NewestFeedAsync()).RefuseToEnd();

        var lettingGo = await CameraBench.OutcomeOfAsync(held.LetGoAsync(LetGoWhy.Asked));
        var end = await held.Ended.WaitAsync(Patience);
        rig.Rest(OpenCameraLimits.RestAfterAHold);
        var again = await CameraBench.OutcomeOfAsync(rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None));

        Assert.That(lettingGo, CameraBench.FailedAsTheModule(PartReason.CannotClose));
        Assert.That(end, Is.EqualTo(new OpenCameraEnd(OpenCameraEndedBy.Lost, PartReason.CannotClose)));
        Assert.That(again, CameraBench.FailedAsTheModule(PartReason.CannotClose));
        Assert.That((rig.Openings, rig.Bench.Port.MostPrograms), Is.EqualTo((1, 1)));
    }

    /// <summary>
    /// The closing itself hangs. Its owner waits no longer than the limit, and the module is down for it.
    /// </summary>
    [Test]
    public async Task AClosingThatHangs_IsWaitedForNoLongerThanItsLimit()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);
        rig.Bench.Port.HoldClosings();

        var lettingGo = held.LetGoAsync(LetGoWhy.Asked);
        await FeedBench.AssertComesAsync(rig.Bench.Port.ClosingReached, "it never began to close");
        rig.Rest(OpenCameraLimits.LongestClosing - TimeSpan.FromTicks(1));
        bool wasTooSoon = !await CameraBench.IsStillWaitingAsync(lettingGo);
        rig.Rest(TimeSpan.FromTicks(1));
        var outcome = await CameraBench.OutcomeOfAsync(lettingGo);
        var module = await rig.Bench.ModuleAsync();
        rig.Bench.Port.LetClosingsGo();

        Assert.That(wasTooSoon, Is.False);
        Assert.That(outcome, CameraBench.FailedAsTheModule(PartReason.CannotClose));
        Assert.That(module.Reason, Is.EqualTo(PartReason.CannotClose));
    }

    /// <summary>
    /// It is let go of once more while its program still ends, for another reason. Both hear the first one.
    /// </summary>
    [Test]
    public async Task LetGoAgainWhileItCloses_TheFirstReasonStays()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);
        rig.Bench.Port.HoldClosings();

        var first = held.LetGoAsync(LetGoWhy.State);
        await FeedBench.AssertComesAsync(rig.Bench.Port.ClosingReached, "it never began to close");
        bool isHeld = held.HoldOn(rig.FarOff);
        var second = held.LetGoAsync(LetGoWhy.Asked);
        rig.Bench.Port.LetClosingsGo();

        Assert.That(isHeld, Is.False);
        Assert.That((await Task.WhenAll(first, second).WaitAsync(Patience)).Select(end => end.By),
            Is.All.EqualTo(OpenCameraEndedBy.State));
    }

    /// <summary>
    /// The camera is lost with nobody asking anything after it. The loss is noted once all the same, and the camera
    /// stays shut past its rest, until a trial has proved it.
    /// </summary>
    [Test]
    public async Task ALostCamera_IsNotedOnce_AndStaysShutUntilATrial()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);

        (await rig.NewestFeedAsync()).Die();
        await held.Ended.WaitAsync(Patience);
        await rig.Bench.Driver.NotesWritten.WaitAsync(Patience);
        var noted = rig.Bench.Journal.Findings.ToArray();
        rig.Rest(OpenCameraLimits.RestAfterAHold);
        var beforeATrial = await CameraBench.OutcomeOfAsync(rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None));
        rig.Rest(CameraModuleState.FailureHoldOff - OpenCameraLimits.RestAfterAHold);
        await rig.Bench.FinishOpeningAsync(rig.Bench.Driver.TakeTrialAsync(CancellationToken.None), opening: 3);
        await OpenAsync(rig);

        Assert.That(noted, Is.EqualTo(new[] { CameraFinding.Opened, CameraFinding.CameraLost }));
        Assert.That(beforeATrial, Is.TypeOf<PartFailedException>());
        Assert.That(rig.Bench.Journal.Findings.Count(finding => finding is CameraFinding.CameraLost), Is.EqualTo(1));
        Assert.That(rig.Bench.Port.MostPrograms, Is.EqualTo(1));
    }

    /// <summary>
    /// Its owner said nothing and nobody asks anything. The camera closes by itself, and a program that won't go then
    /// is still told by its health.
    /// </summary>
    [Test]
    public async Task ASilentOwnersCamera_ThatWontClose_IsToldByItsHealth()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);
        (await rig.NewestFeedAsync()).RefuseToEnd();

        for (var left = OpenCameraLimits.LongestWithoutAWord; left > FeedBench.Pace; left -= FeedBench.Pace)
            await rig.SendNextAsync();
        rig.Rest(FeedBench.Pace);
        await held.Ended.WaitAsync(Patience);

        Assert.That((await rig.Bench.ModuleAsync()).Reason, Is.EqualTo(PartReason.CannotClose));
    }

    /// <summary>
    /// Its owner leaves just as the first picture comes, too late to call the opening off and too soon to have the
    /// camera in hand. It is let go for them, at once and not only once they were silent too long.
    /// </summary>
    [Test]
    public async Task AnOwnerWhoLeavesAsTheFirstPictureComes_LeavesNothingOpen()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        using var leaving = new CancellationTokenSource();
        var opener = new LeavingOpener(rig.Bench.Hardware, leaving);
        var opening = opener.BuildHolding(rig.Bench).OpenAsync(rig.FarOff, leaving.Token);

        await rig.SendNextAsync();
        var outcome = await CameraBench.OutcomeOfAsync(opening);

        Assert.That(outcome, Is.InstanceOf<OperationCanceledException>());
        Assert.That(rig.IsProgramThere, Is.False);
    }

    /// <summary>
    /// The clock on the wall is set back while it is held. Each picture keeps the moment it was really taken by the
    /// new time, and the silence and the rest are measured by the steady count.
    /// </summary>
    [Test]
    public async Task AJumpOfTheWallClock_ChangesNeitherTheSilenceNorTheRest()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);

        rig.Bench.Clock.Jump(TimeSpan.FromHours(-1));
        await rig.SendNextAsync();
        bool isHeld = held.HoldOn(rig.FarOff);
        await held.LetGoAsync(LetGoWhy.Asked).WaitAsync(Patience);
        rig.Bench.Clock.Jump(TimeSpan.FromHours(5));
        var tooSoon = await CameraBench.OutcomeOfAsync(rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None));

        Assert.That(isHeld, Is.True);
        Assert.That(tooSoon, Is.TypeOf<CameraHeldBackException>()
            .With.Property(nameof(CameraHeldBackException.Left)).EqualTo(OpenCameraLimits.RestAfterAHold));
    }

    /// <summary>
    /// The clock on the wall is set back while the camera is held until a moment. It still closes when that much steady
    /// time has gone by.
    /// </summary>
    [Test]
    public async Task AJumpOfTheWallClock_MovesNotTheMomentItIsHeldUntil()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var held = await OpenAsync(rig);
        held.HoldOn(SteadyMoment.After(FeedBench.Pace * 2, rig.Clock));

        rig.Bench.Clock.Jump(TimeSpan.FromHours(-1));
        await rig.SendNextAsync();
        bool endedTooSoon = held.Ended.IsCompleted;
        await rig.SendNextAsync();
        var end = await held.Ended.WaitAsync(Patience);

        Assert.That(endedTooSoon, Is.False);
        Assert.That(end, Is.EqualTo(new OpenCameraEnd(OpenCameraEndedBy.Silence)));
    }

    /// <summary>Opens the camera and lets its first picture come.</summary>
    private static async Task<IOpenCamera> OpenAsync(OpeningDriverRig rig)
    {
        var opening = rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None);
        await rig.SendNextAsync();
        return await opening.WaitAsync(Patience);
    }
}
