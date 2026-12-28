using System.Globalization;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Arguments;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Arguments;

/// <summary>
/// What the adapter asks the still utility for. A usual picture asks for the lens held still and nothing else of it,
/// one that looks for focus asks for that search alone, bounded by its settle, and one at a distance names it.
/// </summary>
public sealed class StillArgumentsTests
{
    /// <summary>What every still begins with under the default settings.</summary>
    private static readonly string[] SizeQualityAndTurn =
        ["--nopreview", "--width", "2304", "--height", "1296", "--quality", "93", "--rotation", "0"];

    /// <summary>What every still ends with: itself on standard output, its metadata after it as text.</summary>
    private static readonly string[] Outputs = ["-o", "-", "--metadata", "-", "--metadata-format", "txt"];

    /// <summary>
    /// The three arguments a search for focus never comes with: one takes the picture before any search, one waits for
    /// a search with no end, and one holds the lens where it is told.
    /// </summary>
    private static readonly string[] NeverWithASearch =
        ["--immediate", "--autofocus-on-capture", "--lens-position"];

    /// <summary>
    /// The usual picture, and one asked for with the lens held, ask for the still in this exact order of arguments.
    /// </summary>
    [Test]
    public void AUsualPicture_AsksForExactlyThis_AndSoDoesOneWithTheLensHeld()
    {
        string[] usual = [.. SizeQualityAndTurn, "-t", "1000", "--lens-position", "0.33", .. Outputs];

        Assert.Multiple(() =>
        {
            Assert.That(ArgumentsFor(new StillSettings()), Is.EqualTo(usual));
            Assert.That(ArgumentsFor(new StillSettings(), new PictureFocus.Held()), Is.EqualTo(usual));
        });
    }

    /// <summary>A blank lens place names the utility's own.</summary>
    [Test]
    public void ABlankLensPosition_NamesTheMakersOwnPlace() =>
        Assert.That(ValueOf("--lens-position", ArgumentsFor(new StillSettings { LensDioptres = null })),
            Is.EqualTo("default"));

    /// <summary>
    /// A usual picture that looks for focus searches the whole range at the usual speed, inside the usual settle, and
    /// names no lens place.
    /// </summary>
    [Test]
    public void AUsualPictureThatLooksForFocus_SearchesInsideTheUsualSettle()
    {
        var usual = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal) { KeepsTheUsualTime = true };
        string[] asked =
        [
            .. SizeQualityAndTurn, "-t", "1000", "--autofocus-mode", "auto", "--autofocus-range", "full",
            "--autofocus-speed", "normal", .. Outputs
        ];

        Assert.That(ArgumentsFor(new StillSettings(), usual), Is.EqualTo(asked));
    }

    /// <summary>The photo that proves the camera is always taken with the lens held.</summary>
    [Test]
    public void TheProofOfTheCamera_IsAskedForWithTheLensHeld()
    {
        var started = new List<FakeStillChild>();
        using var camera = new RpicamCameraHardware(new StillSettings(), RpicamLimits.Provisional,
            new FakeTimeProvider(), FakeStillChild.StartingInto(started), () => null);

        _ = camera.ProveAsync(CancellationToken.None);

        Assert.That(started.Single().Arguments, Is.EqualTo(ArgumentsFor(new StillSettings())));
    }

    /// <summary>At the shortest settle a still is still given its time, held and at a distance alike.</summary>
    [Test]
    public void TheShortestSettle_IsNamed_AndNeverTakenAtOnce()
    {
        var settings = new StillSettings { Settle = TimeSpan.FromMilliseconds(500) };
        PictureFocus[] focuses = [new PictureFocus.Held(), new PictureFocus.AtDistance(2.5)];

        Assert.Multiple(() =>
        {
            foreach (var focus in focuses)
            {
                var arguments = ArgumentsFor(settings, focus);
                Assert.That(ValueOf("-t", arguments), Is.EqualTo("500"), $"{focus}");
                Assert.That(arguments, Does.Not.Contain("--immediate"), $"{focus}");
            }
        });
    }

    /// <summary>A lens position is passed in dioptres, written the same in every culture.</summary>
    [Test]
    [SetCulture("de-DE")]
    public void ALensPosition_IsPassedInDioptres_InEveryCulture() =>
        Assert.That(ValueOf("--lens-position", ArgumentsFor(new StillSettings { LensDioptres = 0.15 })),
            Is.EqualTo("0.15"));

    /// <summary>No setting ever makes a usual picture look for focus.</summary>
    [TestCase(500, null)]
    [TestCase(1000, null)]
    [TestCase(500, 0.0)]
    [TestCase(3000, 10.0)]
    public void NoSetting_MakesAUsualPictureLookForFocus(int settleMilliseconds, double? lensDioptres)
    {
        var settings = new StillSettings
        {
            Settle = TimeSpan.FromMilliseconds(settleMilliseconds),
            LensDioptres = lensDioptres
        };

        Assert.That(ArgumentsFor(settings), Has.None.StartsWith("--autofocus"));
    }

    /// <summary>
    /// A picture that looks for focus names its mode, its range and its speed, each an argument of its own, and gives
    /// the search its own settle, though the usual pictures have the shortest one and hold the lens somewhere.
    /// </summary>
    [TestCase(FocusRange.Normal, FocusSpeed.Normal, "normal", "normal")]
    [TestCase(FocusRange.Macro, FocusSpeed.Fast, "macro", "fast")]
    [TestCase(FocusRange.Full, FocusSpeed.Normal, "full", "normal")]
    public void APictureThatLooksForFocus_AsksForExactlyThat(FocusRange range, FocusSpeed speed, string rangeWord,
        string speedWord)
    {
        var settings = new StillSettings { Settle = TimeSpan.FromMilliseconds(500), LensDioptres = 1 };
        string[] asked =
        [
            .. SizeQualityAndTurn, "-t", "3000", "--autofocus-mode", "auto", "--autofocus-range", rangeWord,
            "--autofocus-speed", speedWord, .. Outputs
        ];

        var arguments = ArgumentsFor(settings, new PictureFocus.Automatic(range, speed));

        Assert.Multiple(() =>
        {
            Assert.That(arguments, Is.EqualTo(asked));
            Assert.That(arguments.Intersect(NeverWithASearch), Is.Empty);
        });
    }

    /// <summary>The search is given the time its own setting names.</summary>
    [Test]
    public void ASearch_IsGivenItsOwnSettle()
    {
        var settings = new StillSettings { FocusSettle = TimeSpan.FromMilliseconds(1500) };

        Assert.That(ValueOf("-t", ArgumentsFor(settings, Search())), Is.EqualTo("1500"));
    }

    /// <summary>
    /// The part of the view to focus on is one argument, its left, top, width and height with a dot in every culture,
    /// and none is named when none was asked for.
    /// </summary>
    [Test]
    [SetCulture("de-DE")]
    public void AWindow_IsOneArgument_InEveryCulture()
    {
        var windowed = Search() with { Window = new ViewArea(0.125, 0.25, 0.5, 0.01) };

        Assert.Multiple(() =>
        {
            Assert.That(ValueOf("--autofocus-window", ArgumentsFor(new StillSettings(), windowed)),
                Is.EqualTo("0.125,0.25,0.5,0.01"));
            Assert.That(ArgumentsFor(new StillSettings(), Search()), Does.Not.Contain("--autofocus-window"));
        });
    }

    /// <summary>
    /// A picture at a distance names it in place of the setting's, with a dot in every culture and the usual settle,
    /// and looks for no focus.
    /// </summary>
    [Test]
    [SetCulture("de-DE")]
    public void APictureAtADistance_NamesItsOwn_OverTheSettings()
    {
        var settings = new StillSettings { LensDioptres = 1 };
        string[] asked = [.. SizeQualityAndTurn, "-t", "1000", "--lens-position", "2.5", .. Outputs];

        Assert.That(ArgumentsFor(settings, new PictureFocus.AtDistance(2.5)), Is.EqualTo(asked));
    }

    /// <summary>
    /// Every still, held, at a distance or searching, is told once how the camera sits, so the camera itself turns the
    /// picture of one that sits upside down.
    /// </summary>
    [TestCase(CameraMounting.Upright, "0")]
    [TestCase(CameraMounting.UpsideDown, "180")]
    public void EveryStill_IsToldOnce_HowTheCameraSits(CameraMounting mounting, string rotation)
    {
        var settings = new StillSettings { Mounting = mounting };
        PictureFocus[] focuses = [new PictureFocus.Held(), new PictureFocus.AtDistance(2.5), Search()];

        Assert.Multiple(() =>
        {
            foreach (var focus in focuses)
            {
                var arguments = ArgumentsFor(settings, focus);
                Assert.That(arguments.Count(argument => argument == "--rotation"), Is.EqualTo(1), $"{focus}");
                Assert.That(ValueOf("--rotation", arguments), Is.EqualTo(rotation), $"{focus}");
            }
        });
    }

    /// <summary>A way of sitting that is none of them is refused before any child starts.</summary>
    [Test]
    public void AMountingThatIsNone_IsRefused_BeforeAnyChildStarts()
    {
        var settings = new StillSettings { Mounting = (CameraMounting)7 };
        var started = new List<FakeStillChild>();
        using var camera = new RpicamCameraHardware(settings, RpicamLimits.Provisional, new FakeTimeProvider(),
            FakeStillChild.StartingInto(started), () => null);

        var capture = camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(capture.Exception?.InnerException, Is.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(started, Is.Empty);
        });
    }

    /// <summary>
    /// A zero with a minus sign is written as a plain 0 everywhere, since an argument that starts with a minus could be
    /// taken for an option.
    /// </summary>
    [Test]
    public void AZeroWithAMinusSign_IsWrittenAsAPlainZero()
    {
        var windowed = Search() with { Window = new ViewArea(-0.0, -0.0, 1, 1) };

        Assert.Multiple(() =>
        {
            Assert.That(ValueOf("--lens-position", ArgumentsFor(new StillSettings { LensDioptres = -0.0 })),
                Is.EqualTo("0"));
            Assert.That(ValueOf("--lens-position",
                ArgumentsFor(new StillSettings(), new PictureFocus.AtDistance(-0.0))), Is.EqualTo("0"));
            Assert.That(ValueOf("--autofocus-window", ArgumentsFor(new StillSettings(), windowed)),
                Is.EqualTo("0,0,1,1"));
        });
    }

    /// <summary>
    /// A close-up names the sensor's full mode, its part, its size, its light and its sharpness, each an argument of
    /// its own with a dot in every culture, and focuses on its own part.
    /// </summary>
    [Test]
    [SetCulture("de-DE")]
    public void ACloseUp_AsksForExactlyThis_InEveryCulture()
    {
        var request = new PictureRequest
        {
            Focus = Search(),
            Framing = new PictureFraming { Area = new ViewArea(0.66, 0.645, 0.12, 0.12), Width = 1536 },
            Light = new PictureLight { Ev = -0.7 },
            Finish = new PictureFinish { Sharpness = 1.5 }
        };
        string[] asked =
        [
            "--nopreview", "--mode", "4608:2592:10", "--roi", "0.660048,0.645255,0.120117,0.120177",
            "--width", "1536", "--height", "864", "--quality", "93", "--rotation", "0",
            "-t", "3000", "--autofocus-mode", "auto", "--autofocus-range", "full", "--autofocus-speed", "normal",
            "--autofocus-window", "0.66,0.645,0.12,0.12", "--ev", "-0.7", "--sharpness", "1.5", .. Outputs
        ];

        Assert.That(ArgumentsFor(new StillSettings(), request), Is.EqualTo(asked));
    }

    /// <summary>
    /// A part comes in its own shape, and focus goes to the window that was asked for when there is one.
    /// </summary>
    [Test]
    public void APart_KeepsItsOwnShape_AndAGivenWindowStays()
    {
        var request = new PictureRequest
        {
            Focus = Search() with { Window = new ViewArea(0.3, 0.6, 0.1, 0.1) },
            Framing = new PictureFraming { Area = new ViewArea(0.25, 0.5, 0.5, 0.25) }
        };

        var arguments = ArgumentsFor(new StillSettings(), request);

        Assert.Multiple(() =>
        {
            Assert.That(ValueOf("--width", arguments), Is.EqualTo("2304"));
            Assert.That(ValueOf("--height", arguments), Is.EqualTo("656"));
            Assert.That(ValueOf("--autofocus-window", arguments), Is.EqualTo("0.3,0.6,0.1,0.1"));
        });
    }

    /// <summary>
    /// The utility reads a share as a small float and drops what is left of a pixel, and still shows exactly the pixels
    /// the picture was worked out from.
    /// </summary>
    // One pixel fewer than the picture has would be said to a caller as an enlarged picture.
    [Test]
    public void ThePartAskedFor_IsExactlyThePixelsWorkedOut_AsTheUtilityReadsIt()
    {
        var broken = new List<string>();
        for (int step = 0; step <= 920; step++)
        {
            double side = 0.08 + step / 1000d;
            var framing = new PictureFraming { Area = new ViewArea((1 - side) / 2, 0, side, side) };
            var worked = framing.WorkOutReading();

            var arguments = ArgumentsFor(new StillSettings(), new PictureRequest { Framing = framing });

            if (worked.Shown == new ViewArea(0, 0, 1, 1)) continue;
            string roi = ValueOf("--roi", arguments)!;
            if (CropOfTheUtility(roi) != (Math.Round(worked.Shown!.Left * 4608), Math.Round(worked.Shown.Top * 2592),
                    worked.RealPixels!.Width, worked.RealPixels.Height)) broken.Add(roi);
        }

        Assert.That(broken, Is.Empty);
    }

    /// <summary>The whole view at a width its shape doesn't fit names the part shown, so it isn't stretched.</summary>
    [Test]
    public void TheWholeViewAtAWidthItsShapeDoesntFit_NamesThePartItShows()
    {
        var narrower = new PictureRequest { Framing = new PictureFraming { Width = 800 } };

        var arguments = ArgumentsFor(new StillSettings(), narrower);

        Assert.That(ValueOf("--height", arguments), Is.EqualTo("448"));
        Assert.That(ValueOf("--roi", arguments), Is.EqualTo("0.000109,0.002508,1,0.995563"));
    }

    /// <summary>The crop the utility makes of this text, by its own source: floats, cut to whole pixels.</summary>
    /// <seealso href="https://github.com/raspberrypi/rpicam-apps/blob/v1.15.0/core/rpicam_app.cpp">rpicam-apps 1.15.0: where the crop is worked out</seealso>
    private static (double Left, double Top, int Width, int Height) CropOfTheUtility(string roi)
    {
        float[] shares = [.. roi.Split(',').Select(share => float.Parse(share, CultureInfo.InvariantCulture))];
        return ((int)(shares[0] * 4608f), (int)(shares[1] * 2592f),
            (int)(shares[2] * 4608f), (int)(shares[3] * 2592f));
    }

    /// <summary>
    /// The whole view at a width of its own names the full mode too, since the utility would choose one by the
    /// picture's size, and the one it finds for 1536 sees only the middle. It names no part.
    /// </summary>
    [Test]
    public void TheWholeViewAtAWidthOfItsOwn_NamesTheFullMode_AndNoPart()
    {
        var narrower = new PictureRequest { Framing = new PictureFraming { Width = 1536 } };

        var arguments = ArgumentsFor(new StillSettings(), narrower);

        Assert.That(ValueOf("--mode", arguments), Is.EqualTo("4608:2592:10"));
        Assert.That(arguments, Does.Not.Contain("--roi"));
    }

    /// <summary>A darker picture of the usual view differs from the usual one in that alone.</summary>
    [Test]
    public void ADarkerPicture_DiffersFromTheUsualOneInThatAlone()
    {
        var darker = new PictureRequest { Light = new PictureLight { Ev = -0.7 } };
        string[] asked =
        [
            .. SizeQualityAndTurn, "-t", "1000", "--lens-position", "0.33", "--ev", "-0.7", .. Outputs
        ];

        Assert.That(ArgumentsFor(new StillSettings(), darker), Is.EqualTo(asked));
    }

    /// <summary>A search of the whole range at the usual speed.</summary>
    private static PictureFocus.Automatic Search() => new(FocusRange.Full, FocusSpeed.Normal);

    /// <summary>What follows this flag, or none when the flag isn't there.</summary>
    private static string? ValueOf(string flag, IReadOnlyList<string> arguments) =>
        arguments.SkipWhile(argument => argument != flag).ElementAtOrDefault(1);

    /// <summary>
    /// The arguments the adapter starts its child with for one capture under these settings, with this focus or the
    /// usual one.
    /// </summary>
    private static IReadOnlyList<string> ArgumentsFor(StillSettings settings, PictureFocus? focus = null) =>
        ArgumentsFor(settings, focus is null ? PictureRequest.Usual : new PictureRequest { Focus = focus });

    /// <summary>The arguments the adapter starts its child with for this picture under these settings.</summary>
    private static IReadOnlyList<string> ArgumentsFor(StillSettings settings, PictureRequest request)
    {
        var started = new List<FakeStillChild>();
        using var camera = new RpicamCameraHardware(settings, RpicamLimits.Provisional, new FakeTimeProvider(),
            FakeStillChild.StartingInto(started), () => null);

        _ = camera.CaptureStillAsync(request, CancellationToken.None);
        Assert.That(started, Has.Count.EqualTo(1), "nothing was started");
        return started[0].Arguments;
    }
}
