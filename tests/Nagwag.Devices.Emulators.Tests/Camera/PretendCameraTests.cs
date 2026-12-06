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
}
