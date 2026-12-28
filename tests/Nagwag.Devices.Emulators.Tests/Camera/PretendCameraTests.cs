using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Emulators.Tests.Camera;

/// <summary>
/// What only the pretend camera does, beside the contract it keeps: it takes its pictures from a folder, the first by
/// name until a test shows another, answers the health a test sets, and keeps its aim whole in memory.
/// </summary>
public class PretendCameraTests
{
    /// <summary>The bytes of the two pictures each test writes, told apart by their content.</summary>
    private static readonly byte[] PictureA = [0xFF, 0xD8, 0x0A];

    private static readonly byte[] PictureB = [0xFF, 0xD8, 0x0B];

    /// <summary>A folder of the test's own, made fresh for each test.</summary>
    private string _folder = null!;

    /// <summary>Writes b.jpg before a.jpg, so the first by name isn't the first written.</summary>
    [SetUp]
    public void WriteTwoPictures()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-pictures-").FullName;
        File.WriteAllBytes(Path.Combine(_folder, "b.jpg"), PictureB);
        File.WriteAllBytes(Path.Combine(_folder, "a.jpg"), PictureA);
    }

    /// <summary>Takes the test's folder away again.</summary>
    [TearDown]
    public void RemoveThePictures() => Directory.Delete(_folder, recursive: true);

    /// <summary>A pretend camera just made faces home.</summary>
    [Test]
    public void ANewPretendCamera_FacesHome() => Assert.That(new PretendCamera().Aim, Is.EqualTo(AimAngles.Home));

    /// <summary>
    /// A pretend camera just made keeps the Eye's own limits, and finds focus at 50 cm, away from where it holds its
    /// lens, so a picture that looked for focus shows.
    /// </summary>
    [Test]
    public async Task ANewPretendCamera_KeepsTheEyesLimits_AndFindsFocusAtHalfAMetre()
    {
        var camera = new PretendCamera();
        var search = new PictureRequest { Focus = new PictureFocus.Automatic(FocusRange.Normal, FocusSpeed.Normal) };

        var held = await camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        var found = await camera.CaptureAsync(search, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(camera.Limits, Is.EqualTo(PictureLimits.Provisional));
            Assert.That((held.Reading.LensDioptres, held.Reading.Focus, held.Reading.FocusScore),
                Is.EqualTo(((double?)1, FocusResult.Held, (int?)null)));
            Assert.That((found.Reading.LensDioptres, found.Reading.Focus, found.Reading.FocusScore),
                Is.EqualTo(((double?)2, FocusResult.Found, (int?)null)));
        });
    }

    /// <summary>
    /// A tilt of -10 is down: the camera says so as a tilt of -10, the direction and not only the range.
    /// </summary>
    [Test]
    public async Task ATiltOfMinusTen_IsReportedAsMinusTen()
    {
        var camera = new PretendCamera();

        await camera.AimAtAsync(AimAngles.Home with { TiltDegrees = -10 }, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(camera.Aim.TiltDegrees, Is.EqualTo(-10));
            Assert.That(camera.Aim.PanDegrees, Is.Zero);
        });
    }

    /// <summary>
    /// An aim changes both axes as one: a reader never sees the pan of one aim with the tilt of another, however
    /// often the camera is aimed while it reads.
    /// </summary>
    [Test]
    public async Task AnAim_ChangesBothAxesAsOne()
    {
        var camera = new PretendCamera();
        var mixed = 0;

        var aiming = Task.Run(async () =>
        {
            for (var turn = 0; turn < 20_000; turn++)
                await camera.AimAtAsync(turn % 2 == 0 ? new AimAngles(20, -20) : new AimAngles(-20, 20),
                    CancellationToken.None);
        });
        while (!aiming.IsCompleted)
        {
            var aim = camera.Aim;
            if (aim.PanDegrees != -aim.TiltDegrees)
                mixed++;
        }

        await aiming;
        Assert.That(mixed, Is.Zero);
    }

    /// <summary>A camera that was shown nothing answers the first picture by name.</summary>
    [Test]
    public async Task ACapture_AnswersTheFirstPictureByName()
    {
        var camera = new PretendCamera { PicturesFolder = _folder };

        var frame = await camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None);

        Assert.That(frame.Jpeg.ToArray(), Is.EqualTo(PictureA));
    }

    /// <summary>Once a picture is shown, a capture answers that one.</summary>
    [Test]
    public async Task AfterShow_ACapture_AnswersThePictureShown()
    {
        var camera = new PretendCamera { PicturesFolder = _folder };

        camera.Show("b.jpg");
        var frame = await camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None);

        Assert.That(frame.Jpeg.ToArray(), Is.EqualTo(PictureB));
    }

    /// <summary>
    /// A name that isn't one of the folder's pictures is refused, a path out of the folder too, and the picture
    /// shown stays as it was.
    /// </summary>
    [TestCase("missing.jpg")]
    [TestCase("../a.jpg")]
    [TestCase("A.JPG")]
    public async Task ShowingAPictureNotInTheFolder_IsRefused_AndChangesNothing(string fileName)
    {
        var camera = new PretendCamera { PicturesFolder = _folder };

        Assert.Throws<ArgumentException>(() => camera.Show(fileName));
        var frame = await camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None);

        Assert.That(frame.Jpeg.ToArray(), Is.EqualTo(PictureA));
    }

    /// <summary>A folder with no pictures in it can't be captured from.</summary>
    [Test]
    public void AFolderWithNoPictures_IsRefusedOnItsFirstCapture()
    {
        var empty = Directory.CreateTempSubdirectory("nagwag-no-pictures-").FullName;
        var camera = new PretendCamera { PicturesFolder = empty };

        try
        {
            Assert.That(async () => await camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None),
                Throws.InstanceOf<InvalidOperationException>());
        }
        finally
        {
            Directory.Delete(empty);
        }
    }

    /// <summary>A camera given no settings takes the first of its own night pictures.</summary>
    [Test]
    public async Task ACameraWithNoSettings_CapturesNight001_FromItsOwnFolder()
    {
        var own = Path.Combine(AppContext.BaseDirectory, "Camera", "Pictures", "night-001.jpg");

        var frame = await new PretendCamera().CaptureAsync(PictureRequest.Usual, CancellationToken.None);

        Assert.That(frame.Jpeg.ToArray(), Is.EqualTo(File.ReadAllBytes(own)));
    }

    /// <summary>A failure a test sets is answered for that part, and the other part stays ok.</summary>
    [Test]
    public async Task AFailureSet_IsAnsweredForThatPartAlone()
    {
        var camera = new PretendCamera();
        var lost = new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.PositionLost);

        camera.Answer(lost);
        var health = await camera.CheckHealthAsync(CancellationToken.None);

        Assert.That(health, Is.EqualTo(new[] { PartHealth.Ok(DevicePart.CameraModule), lost }));
    }

    /// <summary>
    /// A head set to be lost beside a worse fault refuses an aim with both, as a real head's driver does.
    /// </summary>
    [Test]
    public void AHeadLostBesideAWorseFault_RefusesAnAimWithBoth()
    {
        var camera = new PretendCamera();
        camera.Answer(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.ProtectionLockout,
            PartReason.PositionLost));

        var refused = Assert.ThrowsAsync<PartFailedException>(() =>
            camera.AimAtAsync(AimAngles.Home, CancellationToken.None));

        Assert.That((refused.Reason, refused.Beside),
            Is.EqualTo((PartReason.ProtectionLockout, PartReason.PositionLost)));
    }

    /// <summary>
    /// A camera with motors whose head is lost isn't one without: its reach still says that it turns, and its health
    /// still names the head.
    /// </summary>
    [Test]
    public async Task AMovingCamera_ThatLostItsHead_IsNeverTakenForAFixedOne()
    {
        var camera = new PretendCamera();
        camera.Answer(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.PositionLost));

        var health = await camera.CheckHealthAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(camera.Reach.IsFixed, Is.False);
            Assert.That(health.Select(part => part.Part), Is.EqualTo(ICamera.Parts));
        });
    }

    /// <summary>A camera whose module alone has failed still aims: an aim needs only its head.</summary>
    [Test]
    public async Task WithOnlyItsModuleFailed_AnAimStillTurns()
    {
        var camera = new PretendCamera();
        camera.Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse));

        await camera.AimAtAsync(new AimAngles(20, -10), CancellationToken.None);

        Assert.That(camera.Aim, Is.EqualTo(new AimAngles(20, -10)));
    }

    /// <summary>
    /// A camera whose module has failed says so before it asks its limits, as a real camera's driver does.
    /// </summary>
    [Test]
    public void WithItsModuleFailed_APicturePastItsLimits_FailsAsTheModule()
    {
        var camera = new PretendCamera();
        camera.Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse));
        var tooNear = new PictureRequest { Focus = new PictureFocus.AtDistance(11) };

        var refused = Assert.ThrowsAsync<PartFailedException>(() =>
            camera.CaptureAsync(tooNear, CancellationToken.None));

        Assert.That(refused.Part, Is.EqualTo(DevicePart.CameraModule));
    }

    /// <summary>A camera whose head alone has failed still takes a picture: a capture needs only its module.</summary>
    [Test]
    public async Task WithOnlyItsHeadFailed_ACaptureStillAnswers()
    {
        var stuck = new PretendCamera();
        stuck.Answer(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault));

        var frame = await stuck.CaptureAsync(PictureRequest.Usual, CancellationToken.None);

        Assert.That(frame.Jpeg.IsEmpty, Is.False);
    }

    /// <summary>A part the camera doesn't hold is refused, naming the health as what's wrong.</summary>
    [Test]
    public void APartItDoesntHold_IsRefused()
    {
        var radar = new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse);

        var refusal = Assert.Throws<ArgumentException>(() => new PretendCamera().Answer(radar));

        Assert.That(refusal.ParamName, Is.EqualTo("health"));
    }
}
