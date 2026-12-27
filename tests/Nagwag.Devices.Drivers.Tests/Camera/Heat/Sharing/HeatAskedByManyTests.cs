using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Power;
using Nagwag.Devices.Drivers.Tests.Clocks;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Camera.Heat;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Sharing;

/// <summary>
/// Many tell of the camera's heat and ask about it at the same moment. Each has its turn whole, in the order they come,
/// and what somebody saw before a photo says nothing of the camera after it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeatAskedByManyTests
{
    /// <summary>Who comes while a photo's number is being handed in.</summary>
    public enum Comer
    {
        /// <summary>One more reading of the Pi's chip, a cool one.</summary>
        PiReading,

        /// <summary>Somebody about to look at the camera's power.</summary>
        LooksBeginning,

        /// <summary>What such a look found.</summary>
        Look,

        /// <summary>The next program of the camera.</summary>
        ProgramsBeginning,

        /// <summary>The end of the photo's own program.</summary>
        ProgramsEnd,

        /// <summary>Somebody who wants to know what the camera may do.</summary>
        QuestionForTheStage,

        /// <summary>Somebody who wants to know how long the camera has rested.</summary>
        QuestionForTheRest
    }

    /// <summary>What a photo does between a look's beginning and what it found.</summary>
    public enum Photo
    {
        /// <summary>It begins, and is still under way.</summary>
        Begins,

        /// <summary>It begins and ends with a picture.</summary>
        BeginsAndEnds,

        /// <summary>It begins and ends with a failure.</summary>
        BeginsAndFails,

        /// <summary>It was under way already as the look began, and ends.</summary>
        WasUnderWayAndEnds
    }

    /// <summary>
    /// A photo's 50 is being handed in, and the clock keeps it as it asks the time. Nobody else has a turn until it has
    /// had its own, nor asks the time before that, and what they hear is that the camera stops.
    /// </summary>
    [Test]
    public async Task OneAtATime_AndInOrder([Values] Comer comer)
    {
        var clock = new HeldClock();
        var heat = new CameraHeat(HeatLimits.Highest, clock);
        var cool = new PiTemperature(40, clock.GetTimestamp());
        heat.BeginProgram();
        var look = heat.BeginLook();

        clock.KeepTheNext();
        var photo = Task.Run(() => heat.JudgeCamera(50));
        Assert.That(await CameraBench.OutcomeOfAsync(clock.Reached), Is.Null);
        int askedBefore = clock.TimesAsked;

        var came = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        List<HeatStage?> heard = [];
        var other = Task.Run(() =>
        {
            came.SetResult();
            Come();
        });
        await came.Task;
        bool waited = await CameraBench.IsStillWaitingAsync(other);
        int askedMeanwhile = clock.TimesAsked - askedBefore;

        clock.LetGo();
        Assert.That(await CameraBench.OutcomeOfAsync(Task.WhenAll(photo, other)), Is.Null);
        heard.Add(await photo);
        heard.Add(heat.JudgeNow());

        Assert.Multiple(() =>
        {
            Assert.That(waited, Is.True, "it had its turn while the photo still had its own");
            Assert.That(askedMeanwhile, Is.Zero, "it took its time before its turn");
            Assert.That(heard, Is.All.EqualTo(HeatStage.Stopped));
        });

        void Come()
        {
            switch (comer)
            {
                case Comer.PiReading:
                    heard.Add(heat.JudgePi(cool));
                    break;
                case Comer.LooksBeginning:
                    heat.BeginLook();
                    break;
                case Comer.Look:
                    heat.TakeLook(look, CameraPowerStatus.Off, holdsAChild: false);
                    break;
                case Comer.ProgramsBeginning:
                    heat.BeginProgram();
                    break;
                case Comer.ProgramsEnd:
                    heat.EndProgram();
                    break;
                case Comer.QuestionForTheStage:
                    heard.Add(heat.JudgeNow());
                    break;
                case Comer.QuestionForTheRest:
                    heat.RestNow();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(comer));
            }
        }
    }

    /// <summary>
    /// A look hangs over a photo, and then says that the camera is off. It starts no rest, whatever became of the
    /// photo, and once the photo is over the next look does.
    /// </summary>
    [Test]
    public async Task ALookFromBeforeAPhoto_StartsNoRest([Values] Photo photo)
    {
        var bench = new CameraBench();
        var power = new PretendCameraPower();
        var reader = new CameraPowerReader(power, bench.Clock);
        var held = bench.Hardware.Hold();
        var hung = power.HangRead();

        // The photo is the start's own, which needs nothing before it.
        var taken = photo is Photo.WasUnderWayAndEnds ? TakePhotoAsync() : null;
        var looking = LookAsync(bench, reader);
        await hung.Reached;
        taken ??= TakePhotoAsync();
        if (photo is not Photo.Begins) await EndPhotoAsync();
        hung.LetGo();
        var rest = await looking;

        if (photo is Photo.Begins) await EndPhotoAsync();
        bench.Clock.Advance(TimeSpan.FromSeconds(1));
        var restAfterTheNext = await LookAsync(bench, reader);

        Assert.Multiple(() =>
        {
            Assert.That(rest, Is.Null, "a look from before the photo's end started a rest");
            Assert.That(restAfterTheNext, Is.EqualTo(TimeSpan.Zero), "the next look didn't start it");
        });

        async Task<Exception?> TakePhotoAsync() =>
            await CameraBench.OutcomeOfAsync(bench.Driver.QualifyAsync(CancellationToken.None));

        async Task EndPhotoAsync()
        {
            await CameraBench.ReachedAsync(held);
            if (photo is Photo.BeginsAndFails) held.Fail(CameraCause.ExitFailed);
            held.Release();
            Assert.That(await taken!, photo is Photo.BeginsAndFails ? Is.Not.Null : Is.Null);
        }
    }

    /// <summary>A look that takes 1.9 seconds, with no photo in between, starts the rest as it ends.</summary>
    [Test]
    public async Task ALongLook_StartsTheRestAtItsEnd()
    {
        var bench = new CameraBench();
        var power = new PretendCameraPower();
        var hung = power.HangRead();
        var looking = LookAsync(bench, new CameraPowerReader(power, bench.Clock));
        await hung.Reached;

        bench.Clock.Advance(TimeSpan.FromSeconds(1.9));
        hung.LetGo();
        var rest = await looking;
        bench.Clock.Advance(TimeSpan.FromSeconds(1));

        Assert.Multiple(() =>
        {
            Assert.That(rest, Is.EqualTo(TimeSpan.Zero));
            Assert.That(bench.Heat.RestNow(), Is.EqualTo(TimeSpan.FromSeconds(1)));
        });
    }

    /// <summary>
    /// Looks at the camera's power once, as a round of a watch over it does, and gives how long the camera has rested
    /// by then.
    /// </summary>
    private static async Task<TimeSpan?> LookAsync(CameraBench bench, CameraPowerReader reader)
    {
        var look = bench.Heat.BeginLook();
        var status = await reader.ReadStatusAsync(CancellationToken.None);
        bench.Heat.TakeLook(look, status, bench.Hardware.HoldsAChild);
        return bench.Heat.RestNow();
    }
}
