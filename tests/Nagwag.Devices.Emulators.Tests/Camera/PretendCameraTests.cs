using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Emulators.Tests.Camera;

/// <summary>
/// The pretend camera starts at home and faces whatever pan and tilt it was last aimed at. It takes its pictures
/// from a folder, the first by name until a test shows another.
/// </summary>
public class PretendCameraTests
{
    /// <summary>The bytes of the two pictures each test writes, told apart by their content.</summary>
    private static readonly byte[] PictureA = [0xFF, 0xD8, 0x0A];

    private static readonly byte[] PictureB = [0xFF, 0xD8, 0x0B];

    /// <summary>When the fixed clock says a picture is taken.</summary>
    private static readonly DateTimeOffset Taken = new(2026, 12, 6, 22, 15, 0, TimeSpan.Zero);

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

    /// <summary>A camera that was never aimed faces home, 0 on both axes.</summary>
    [Test]
    public void ANewCamera_FacesHome() =>
        Assert.That(new PretendCamera().Aim, Is.EqualTo(AimAngles.Home));

    /// <summary>Aimed at a pan and a tilt, it faces both, left and right, up and down, to each end.</summary>
    [TestCase(30, 0)]
    [TestCase(-35, 35)]
    [TestCase(35, -35)]
    [TestCase(0, -10)]
    public async Task AimedAtAPanAndATilt_ItFacesBoth(int pan, int tilt)
    {
        var camera = new PretendCamera();

        await camera.AimAtAsync(new AimAngles(pan, tilt), CancellationToken.None);

        Assert.That(camera.Aim, Is.EqualTo(new AimAngles(pan, tilt)));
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
    /// An aim whose caller has already given up is not started, and the camera stays where it reached.
    /// </summary>
    [Test]
    public async Task AnAimAlreadyCancelled_Throws_AndNeitherAxisMoves()
    {
        var camera = await AimedAt(10, 5);

        Assert.That(async () => await camera.AimAtAsync(new AimAngles(30, -20), new CancellationToken(canceled: true)),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(camera.Aim, Is.EqualTo(new AimAngles(10, 5)));
    }

    /// <summary>
    /// Asked one degree past any of its four ends, or far past one, the camera refuses on its own, naming the aim, and
    /// neither axis moves.
    /// </summary>
    [TestCase(36, 0)]
    [TestCase(-36, 0)]
    [TestCase(0, 36)]
    [TestCase(0, -36)]
    [TestCase(-400, 0)]
    public async Task AnAimPastAnyEnd_Throws_AndNeitherAxisMoves(int pan, int tilt)
    {
        var camera = await AimedAt(10, 5);

        var refusal = Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            camera.AimAtAsync(new AimAngles(pan, tilt), CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(refusal?.ParamName, Is.EqualTo("aim"));
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(10, 5)));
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

        var frame = await camera.CaptureAsync(CancellationToken.None);

        Assert.That(frame.Jpeg.ToArray(), Is.EqualTo(PictureA));
    }

    /// <summary>Once a picture is shown, a capture answers that one.</summary>
    [Test]
    public async Task AfterShow_ACapture_AnswersThePictureShown()
    {
        var camera = new PretendCamera { PicturesFolder = _folder };

        camera.Show("b.jpg");
        var frame = await camera.CaptureAsync(CancellationToken.None);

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
        var frame = await camera.CaptureAsync(CancellationToken.None);

        Assert.That(frame.Jpeg.ToArray(), Is.EqualTo(PictureA));
    }

    /// <summary>A picture is stamped with the camera's clock.</summary>
    [Test]
    public async Task APicture_IsTakenAtTheClocksTime()
    {
        var camera = new PretendCamera
        {
            PicturesFolder = _folder,
            Clock = new FixedClock(Taken)
        };

        var frame = await camera.CaptureAsync(CancellationToken.None);

        Assert.That(frame.TakenAtUtc, Is.EqualTo(Taken));
    }

    /// <summary>A capture whose caller has already given up takes no picture.</summary>
    [Test]
    public void ACaptureAlreadyCancelled_Throws()
    {
        var camera = new PretendCamera { PicturesFolder = _folder };

        Assert.That(async () => await camera.CaptureAsync(new CancellationToken(canceled: true)),
            Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A folder with no pictures in it can't be captured from.</summary>
    [Test]
    public void AFolderWithNoPictures_IsRefusedOnItsFirstCapture()
    {
        var empty = Directory.CreateTempSubdirectory("nagwag-no-pictures-").FullName;
        var camera = new PretendCamera { PicturesFolder = empty };

        try
        {
            Assert.That(async () => await camera.CaptureAsync(CancellationToken.None),
                Throws.InstanceOf<InvalidOperationException>());
        }
        finally
        {
            Directory.Delete(empty);
        }
    }

    /// <summary>A camera given no settings takes the first of its own night pictures, a JPEG.</summary>
    [Test]
    public async Task ACameraWithNoSettings_CapturesNight001_FromItsOwnFolder()
    {
        var own = Path.Combine(AppContext.BaseDirectory, "Camera", "Pictures", "night-001.jpg");

        var frame = await new PretendCamera().CaptureAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(frame.Jpeg.ToArray(), Is.EqualTo(File.ReadAllBytes(own)));
            Assert.That(frame.Jpeg.Span[..2].ToArray(), Is.EqualTo(new byte[] { 0xFF, 0xD8 }));
        });
    }

    /// <summary>A new camera answers for its two parts, the camera module and the head's position, both ok.</summary>
    [Test]
    public async Task ANewCamera_AnswersItsTwoPartsOk()
    {
        var health = await new PretendCamera().CheckHealthAsync(CancellationToken.None);

        Assert.That(health,
            Is.EqualTo(new[] { PartHealth.Ok(DevicePart.CameraModule), PartHealth.Ok(DevicePart.HeadPosition) }));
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
    /// With its head failed, an aim fails as a real driver's would, naming the head and why, and neither axis moves; a
    /// failed camera module alone still aims.
    /// </summary>
    [Test]
    public async Task WithItsHeadFailed_AnAimFailsNamingTheHead_AndNeitherAxisMoves()
    {
        var camera = await AimedAt(10, 5);
        var stuck = new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault);
        camera.Answer(stuck);

        var failure = Assert.ThrowsAsync<PartFailedException>(() =>
            camera.AimAtAsync(new AimAngles(20, -5), CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Part, Is.EqualTo(DevicePart.HeadPosition));
            Assert.That(failure?.Reason, Is.EqualTo(PartReason.HardwareFault));
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(10, 5)));
        });
    }

    /// <summary>
    /// A head that lost its position fails every aim with the head's PositionLost, one past its reach too, moves
    /// neither axis, and goes on answering PositionLost after the aim, until it knows again.
    /// </summary>
    [TestCase(0, 0)]
    [TestCase(90, 0)]
    [TestCase(0, -90)]
    public async Task WithItsPositionLost_AnAimFailsAsPositionLost_AndItsHealthStaysLost(int pan, int tilt)
    {
        var camera = await AimedAt(10, 5);
        var lost = new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.PositionLost);
        camera.Answer(lost);

        var failure = Assert.ThrowsAsync<PartFailedException>(() =>
            camera.AimAtAsync(new AimAngles(pan, tilt), CancellationToken.None));
        var health = await camera.CheckHealthAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Part, Is.EqualTo(DevicePart.HeadPosition));
            Assert.That(failure?.Reason, Is.EqualTo(PartReason.PositionLost));
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(10, 5)));
            Assert.That(health, Does.Contain(lost));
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
    /// With its module failed, a picture fails as a real driver's would, naming the module and why; a failed head
    /// alone still takes one.
    /// </summary>
    [Test]
    public async Task WithItsModuleFailed_ACaptureFailsNamingTheModule_AndAFailedHeadAloneDoesNot()
    {
        var blind = new PretendCamera();
        blind.Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse));
        var stuck = new PretendCamera();
        stuck.Answer(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault));

        var failure = Assert.ThrowsAsync<PartFailedException>(() => blind.CaptureAsync(CancellationToken.None));
        var frame = await stuck.CaptureAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Part, Is.EqualTo(DevicePart.CameraModule));
            Assert.That(failure?.Reason, Is.EqualTo(PartReason.NoResponse));
            Assert.That(frame.Jpeg.IsEmpty, Is.False);
        });
    }

    /// <summary>A part the camera doesn't hold is refused, naming the health as what's wrong.</summary>
    [Test]
    public void APartItDoesntHold_IsRefused()
    {
        var radar = new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse);

        var refusal = Assert.Throws<ArgumentException>(() => new PretendCamera().Answer(radar));

        Assert.That(refusal.ParamName, Is.EqualTo("health"));
    }

    /// <summary>A check whose caller has already given up answers nothing.</summary>
    [Test]
    public void ACheckAlreadyCancelled_Throws() =>
        Assert.That(async () => await new PretendCamera().CheckHealthAsync(new CancellationToken(canceled: true)),
            Throws.InstanceOf<OperationCanceledException>());

    /// <summary>A camera already aimed at this pan and tilt, so a test can see that neither axis moved after.</summary>
    private static async Task<PretendCamera> AimedAt(int pan, int tilt)
    {
        var camera = new PretendCamera();
        await camera.AimAtAsync(new AimAngles(pan, tilt), CancellationToken.None);
        return camera;
    }
}
