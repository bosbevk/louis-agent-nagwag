using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Emulators.Tests.Camera;

/// <summary>
/// The pretend camera starts straight ahead and faces whatever angle it was last turned to. It takes its pictures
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

    /// <summary>A camera that was never turned faces straight ahead.</summary>
    [Test]
    public void ANewCamera_FacesStraightAhead() =>
        Assert.That(new PretendCamera().Degrees, Is.Zero);

    /// <summary>Turned to an angle, it faces that angle, left as well as right.</summary>
    [TestCase(30)]
    [TestCase(-35)]
    public async Task TurnedToAnAngle_ItFacesThatAngle(int degrees)
    {
        var camera = new PretendCamera();

        await camera.PanToAsync(degrees, CancellationToken.None);

        Assert.That(camera.Degrees, Is.EqualTo(degrees));
    }

    /// <summary>A pan whose caller has already given up is not started, and the camera stays straight ahead.</summary>
    [Test]
    public void APanAlreadyCancelled_Throws_AndTheCameraDoesNotMove()
    {
        var camera = new PretendCamera();

        Assert.That(async () => await camera.PanToAsync(30, new CancellationToken(canceled: true)),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(camera.Degrees, Is.Zero);
    }

    /// <summary>Asked past its reach, the camera refuses on its own and stays where it was.</summary>
    [TestCase(36)]
    [TestCase(-400)]
    public void APanPastItsReach_Throws_AndTheCameraDoesNotMove(int degrees)
    {
        var camera = new PretendCamera();

        Assert.That(async () => await camera.PanToAsync(degrees, CancellationToken.None),
            Throws.InstanceOf<ArgumentOutOfRangeException>());
        Assert.That(camera.Degrees, Is.Zero);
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
    /// With its head failed, a pan fails as a real driver's would, naming the head and why, and the camera stays
    /// where it was; a failed camera module alone still turns.
    /// </summary>
    [Test]
    public async Task WithItsHeadFailed_APanFailsNamingTheHead_AndTheCameraDoesNotMove()
    {
        var camera = new PretendCamera();
        await camera.PanToAsync(10, CancellationToken.None);
        var stuck = new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault);
        camera.Answer(stuck);

        var failure = Assert.ThrowsAsync<PartFailedException>(() => camera.PanToAsync(20, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Part, Is.EqualTo(DevicePart.HeadPosition));
            Assert.That(failure?.Reason, Is.EqualTo(PartReason.HardwareFault));
            Assert.That(camera.Degrees, Is.EqualTo(10));
        });
    }

    /// <summary>A camera whose module alone has failed still turns: the pan needs only its head.</summary>
    [Test]
    public async Task WithOnlyItsModuleFailed_APanStillTurns()
    {
        var camera = new PretendCamera();
        camera.Answer(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.NoResponse));

        await camera.PanToAsync(20, CancellationToken.None);

        Assert.That(camera.Degrees, Is.EqualTo(20));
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
}
