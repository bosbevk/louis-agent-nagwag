using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Drivers.Tests.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera;

/// <summary>
/// When a picture says it was taken, on the fake clock: at the sensor's own time when that falls within the call, and
/// otherwise at the clock's reading before the still was asked for, the earliest the exposure could be, noting why.
/// </summary>
public sealed class CameraStampTests
{
    /// <summary>How long each still takes on the bench's clock, between its asking and its coming back.</summary>
    private static readonly TimeSpan StillTakes = TimeSpan.FromSeconds(3);

    /// <summary>A sensor time within the call is the picture's stamp, and nothing is noted.</summary>
    [Test]
    public async Task ASensorTimeInsideTheCall_IsTheStamp()
    {
        var bench = await CameraBench.QualifiedAsync();
        var asked = bench.Clock.GetUtcNow();
        var exposed = asked + TimeSpan.FromSeconds(2);
        bench.Hardware.SetSensorTime(exposed);
        var notesBefore = bench.Journal.Notes.Count;

        var frame = await CaptureTakingAsync(bench);

        Assert.Multiple(() =>
        {
            Assert.That(frame?.TakenAtUtc, Is.EqualTo(exposed));
            Assert.That(bench.Journal.Notes, Has.Count.EqualTo(notesBefore));
        });
    }

    /// <summary>
    /// With no sensor time a picture is stamped with the reading before the still, never the later one when the port
    /// gives it back, which is always late by the encode, the write and the exit.
    /// </summary>
    [Test]
    public async Task NoSensorTime_StampsTheReadingBeforeTheStill()
    {
        var bench = await CameraBench.QualifiedAsync();
        var asked = bench.Clock.GetUtcNow();

        var frame = await CaptureTakingAsync(bench);

        Assert.Multiple(() =>
        {
            Assert.That(frame?.TakenAtUtc, Is.EqualTo(asked));
            Assert.That(frame?.Jpeg.Span[..2].ToArray(), Is.EqualTo(new byte[] { 0xFF, 0xD8 }));
        });
    }

    /// <summary>A sensor time that goes missing is noted once, and not again while it stays missing.</summary>
    [Test]
    public async Task AMissingSensorTime_IsNotedOnce_WhileItStaysMissing()
    {
        var bench = await CameraBench.QualifiedAsync();

        await CaptureTakingAsync(bench);
        await CaptureTakingAsync(bench);

        Assert.That(bench.Journal.Findings.Count(finding => finding == CameraFinding.SensorTimeMissing),
            Is.EqualTo(1));
    }

    /// <summary>A sensor time seen within the call and then missing again is noted again.</summary>
    [Test]
    public async Task ASensorTimeSeenThenMissing_IsNotedAgain()
    {
        var bench = await CameraBench.QualifiedAsync();
        await CaptureTakingAsync(bench);

        bench.Hardware.SetSensorTime(bench.Clock.GetUtcNow() + TimeSpan.FromSeconds(1));
        await CaptureTakingAsync(bench);
        bench.Hardware.SetSensorTime(null);
        await CaptureTakingAsync(bench);

        Assert.That(bench.Journal.Findings.Count(finding => finding == CameraFinding.SensorTimeMissing),
            Is.EqualTo(2));
    }

    /// <summary>
    /// A sensor time before the call, after it, or read a thousand times too small stamps the reading before the
    /// still, and is noted every time with the time the sensor gave.
    /// </summary>
    [TestCaseSource(nameof(TimesOutsideTheCall))]
    public async Task ASensorTimeOutsideTheCall_StampsTheReadingBefore_AndIsNotedWithIt(
        Func<DateTimeOffset, DateTimeOffset> givenFromAsking)
    {
        var bench = await CameraBench.QualifiedAsync();
        var asked = bench.Clock.GetUtcNow();
        var given = givenFromAsking(asked);
        bench.Hardware.SetSensorTime(given);

        var frame = await CaptureTakingAsync(bench);

        Assert.Multiple(() =>
        {
            Assert.That(frame?.TakenAtUtc, Is.EqualTo(asked));
            Assert.That(bench.Journal.Notes.LastOrDefault(),
                Is.EqualTo(new CameraNote(DevicePart.CameraModule, CameraFinding.SensorTimeOutsideCall,
                    SensorTimeUtc: given)));
        });
    }

    /// <summary>
    /// A capture its caller called off in the moment the port gave its still gives no picture and notes nothing.
    /// </summary>
    [Test]
    public async Task ACaptureCalledOffAfterThePortGaveItsStill_GivesNoFrame_AndNotesNothing()
    {
        using var callOff = new CancellationTokenSource();
        var hardware = new LateCallOffHardware(callOff);
        var journal = new RecordingCameraJournal();
        var clock = new FakeTimeProvider();
        var watch = QuietWatch.BuildOver(new CameraHeat(HeatLimits.Highest, clock));
        var driver = new CameraDriver(hardware, watch, journal, clock);
        await driver.QualifyAsync(CancellationToken.None);
        var notesBefore = journal.Notes.Count;

        hardware.CallerLeaves = true;
        var outcome = await CameraBench.OutcomeOfAsync(driver.CaptureAsync(PictureRequest.Usual, callOff.Token));

        Assert.Multiple(() =>
        {
            Assert.That(outcome, Is.InstanceOf<OperationCanceledException>());
            Assert.That(journal.Notes, Has.Count.EqualTo(notesBefore));
        });
    }

    /// <summary>
    /// Sensor times outside the call, each from the moment the still was asked for: a second before it, a second after
    /// the still came back, and microseconds read as nanoseconds, which lands in 1970.
    /// </summary>
    private static IEnumerable<TestCaseData> TimesOutsideTheCall()
    {
        Func<DateTimeOffset, DateTimeOffset> before = asked => asked - TimeSpan.FromSeconds(1);
        Func<DateTimeOffset, DateTimeOffset> after = asked => asked + StillTakes + TimeSpan.FromSeconds(1);
        Func<DateTimeOffset, DateTimeOffset> thousandTimesSmall = asked =>
            DateTimeOffset.UnixEpoch.AddTicks((asked - DateTimeOffset.UnixEpoch).Ticks / 1000);

        yield return new TestCaseData(before).SetArgDisplayNames("before the asking");
        yield return new TestCaseData(after).SetArgDisplayNames("after the return");
        yield return new TestCaseData(thousandTimesSmall).SetArgDisplayNames("a thousand times too small");
    }

    /// <summary>
    /// One capture whose still takes its time on the bench's clock, and the picture it gave, or none when it failed.
    /// </summary>
    private static async Task<CameraFrame?> CaptureTakingAsync(CameraBench bench)
    {
        var held = bench.Hardware.Hold();
        var capture = bench.Driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        await CameraBench.ReachedAsync(held);

        bench.Clock.Advance(StillTakes);
        held.Release();

        Assert.That(await CameraBench.OutcomeOfAsync(capture), Is.Null, "the capture failed");
        return capture.Result;
    }
}
