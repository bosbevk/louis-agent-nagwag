using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Tests.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam;

/// <summary>
/// What the adapter asks the still utility for: no preview, the still on standard output, its size and quality, a
/// settle or the first frame, a lens held still, and never an autofocus cycle, whose wait has no end. A picture with a
/// focus of its own is refused, since no argument here asks for one.
/// </summary>
public sealed class StillArgumentsTests
{
    /// <summary>The flag that would start an autofocus cycle before the still.</summary>
    private const string AutofocusOnCapture = "--autofocus-on-capture";

    /// <summary>Each way to focus that isn't the held lens.</summary>
    private static IEnumerable<PictureFocus> FocusesOfTheirOwn =>
    [
        new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal),
        new PictureFocus.AtDistance(2.5)
    ];

    /// <summary>
    /// The default settings ask for the still in this exact order of arguments, its metadata after it on standard
    /// output as text.
    /// </summary>
    [Test]
    public void TheDefaults_AskForAStillOnStandardOutput_WithNoPreview_AfterASecondsSettle()
    {
        var arguments = ArgumentsFor(new StillSettings());

        Assert.That(arguments,
            Is.EqualTo(new[]
            {
                "--nopreview", "--width", "2304", "--height", "1296", "--quality", "93", "-t", "1000",
                "--lens-position", "default", "-o", "-", "--metadata", "-", "--metadata-format", "txt"
            }));
    }

    /// <summary>No settle takes the first frame, and never asks for a timeout of zero, which would never end.</summary>
    [Test]
    public void NoSettle_TakesTheFirstFrame_AndNeverAsksForATimeoutOfZero()
    {
        var arguments = ArgumentsFor(new StillSettings { Settle = TimeSpan.Zero });

        Assert.Multiple(() =>
        {
            Assert.That(arguments, Does.Contain("--immediate"));
            Assert.That(arguments, Does.Not.Contain("-t"));
            Assert.That(arguments, Does.Not.Contain("0"));
        });
    }

    /// <summary>A lens position is passed in dioptres, written the same in every culture.</summary>
    [Test]
    [SetCulture("de-DE")]
    public void ALensPosition_IsPassedInDioptres_InEveryCulture()
    {
        var arguments = ArgumentsFor(new StillSettings { LensDioptres = 0.15 }).ToList();

        int at = arguments.IndexOf("--lens-position");
        Assert.That(arguments.ElementAtOrDefault(at + 1), Is.EqualTo("0.15"));
    }

    /// <summary>No setting ever asks for an autofocus cycle.</summary>
    [TestCase(0, null)]
    [TestCase(1000, null)]
    [TestCase(0, 0.0)]
    [TestCase(3000, 10.0)]
    public void NoSetting_AsksForAnAutofocusCycle(int settleMilliseconds, double? lensDioptres)
    {
        var settings = new StillSettings
        {
            Settle = TimeSpan.FromMilliseconds(settleMilliseconds),
            LensDioptres = lensDioptres
        };

        Assert.That(ArgumentsFor(settings), Does.Not.Contain(AutofocusOnCapture));
    }

    /// <summary>
    /// A picture with a focus of its own is refused with nothing started, never taken as a usual one, and the usual
    /// picture after it comes.
    /// </summary>
    [TestCaseSource(nameof(FocusesOfTheirOwn))]
    public async Task APictureWithAFocusOfItsOwn_IsRefused_StartingNothing(PictureFocus focus)
    {
        var started = new List<FakeStillChild>();
        using var camera = CameraStartingInto(started, new StillSettings());

        var refused = camera.CaptureStillAsync(new PictureRequest { Focus = focus }, CancellationToken.None);
        Assert.That(started, Is.Empty);
        Assert.That(await FakeStillChild.OutcomeOfAsync(refused), Is.TypeOf<NotSupportedException>());

        var usual = camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        started.Single().Exit(0, FakeStillChild.Jpeg);
        Assert.That(await FakeStillChild.OutcomeOfAsync(usual), Is.Null);
    }

    /// <summary>
    /// The driver over this adapter hands that refusal to its caller as it is, with no note, and its module stays well.
    /// </summary>
    [TestCaseSource(nameof(FocusesOfTheirOwn))]
    public async Task APictureWithAFocusOfItsOwn_LeavesTheDriversModuleWell(PictureFocus focus)
    {
        var started = new List<FakeStillChild>();
        using var camera = CameraStartingInto(started, new StillSettings());
        var journal = new RecordingCameraJournal();
        var driver = new CameraDriver(camera, journal, new FakeTimeProvider());
        var qualification = driver.QualifyAsync(CancellationToken.None);
        started.Single().Exit(0, FakeStillChild.Jpeg);
        await FakeStillChild.OutcomeOfAsync(qualification);
        int notesBefore = journal.Notes.Count;

        var refused = driver.CaptureAsync(new PictureRequest { Focus = focus }, CancellationToken.None);
        Assert.That(started, Has.Count.EqualTo(1));
        var outcome = await FakeStillChild.OutcomeOfAsync(refused);
        var health = await driver.CheckHealthAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(outcome, Is.TypeOf<NotSupportedException>());
            Assert.That(health, Does.Contain(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(journal.Notes, Has.Count.EqualTo(notesBefore));
        });
    }

    /// <summary>The arguments the adapter starts its child with for one capture under these settings.</summary>
    private static IReadOnlyList<string> ArgumentsFor(StillSettings settings)
    {
        var started = new List<FakeStillChild>();
        using var camera = CameraStartingInto(started, settings);

        _ = camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        return started.Single().Arguments;
    }

    /// <summary>An adapter with these settings, on its own clock, that starts its children into this list.</summary>
    private static RpicamCameraHardware CameraStartingInto(List<FakeStillChild> started, StillSettings settings) =>
        new(settings, RpicamLimits.Provisional, new FakeTimeProvider(), FakeStillChild.StartingInto(started));
}
