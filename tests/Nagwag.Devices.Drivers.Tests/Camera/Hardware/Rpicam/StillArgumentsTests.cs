using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam;

/// <summary>
/// What the adapter asks the still utility for: no preview, the still on standard output, its size and quality, a
/// settle or the first frame, a lens held still, and never an autofocus cycle, whose wait has no end.
/// </summary>
public sealed class StillArgumentsTests
{
    /// <summary>The flag that would start an autofocus cycle before the still.</summary>
    private const string AutofocusOnCapture = "--autofocus-on-capture";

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

    /// <summary>The arguments the adapter starts its child with for one capture under these settings.</summary>
    private static IReadOnlyList<string> ArgumentsFor(StillSettings settings)
    {
        var started = new List<FakeStillChild>();
        using var camera = new RpicamCameraHardware(settings, RpicamLimits.Provisional, new FakeTimeProvider(),
            FakeStillChild.StartingInto(started));

        _ = camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        return started.Single().Arguments;
    }
}
