using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Emulators.Tests.Camera.Opening;

/// <summary>
/// What a test can do to the pretend camera while it is held open: show it another picture, turn its head, or take its
/// pictures away.
/// </summary>
public sealed class HeldPretendCameraTests
{
    /// <summary>How far apart its pictures are.</summary>
    private static readonly TimeSpan Pace = TimeSpan.FromMilliseconds(500);

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 31, 21, 0, 0, TimeSpan.Zero));
    private string _folder = null!;

    /// <summary>A folder with two pictures that can be told apart by their bytes.</summary>
    [SetUp]
    public void MakeTheFolder()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-held-camera-").FullName;
        File.WriteAllBytes(Path.Combine(_folder, "a.jpg"), [1]);
        File.WriteAllBytes(Path.Combine(_folder, "b.jpg"), [2]);
    }

    /// <summary>Lets the folder go.</summary>
    [TearDown]
    public void DeleteTheFolder()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    /// <summary>The next picture is of what it shows by then, and turning its head ends nothing.</summary>
    [Test]
    public async Task ShownSomethingElseAndTurned_ItsNextPictureIsOfThat()
    {
        var camera = Camera();
        var held = await OpenAsync(camera);

        camera.Show("b.jpg");
        await camera.AimAtAsync(new AimAngles(10, 10), CancellationToken.None);
        _clock.Advance(Pace);
        await held.LetGoAsync(LetGoWhy.Asked);

        List<byte> seen = [];
        await foreach (var picture in held.ReadPicturesAsync(CancellationToken.None)) seen.Add(picture.Jpeg.Span[0]);
        Assert.That(seen, Is.EqualTo(new byte[] { 1, 2 }));
        Assert.That((camera.Openings, camera.Closings), Is.EqualTo((1, 1)));
    }

    /// <summary>
    /// A picture it can't read ends the hold as a lost camera, and never throws into the clock that sends it.
    /// </summary>
    [Test]
    public async Task APictureItCantRead_EndsTheHoldAsLost()
    {
        var camera = Camera();
        var held = await OpenAsync(camera);

        Directory.Delete(_folder, recursive: true);
        _clock.Advance(Pace);

        Assert.That(await held.Ended.WaitAsync(TimeSpan.FromSeconds(5)),
            Is.EqualTo(new OpenCameraEnd(OpenCameraEndedBy.Lost, PartReason.HardwareFault)));
    }

    /// <summary>A pretend camera over that folder, showing its first picture.</summary>
    private PretendCamera Camera()
    {
        var camera = new PretendCamera
        {
            Clock = _clock,
            PicturesFolder = _folder
        };
        camera.Show("a.jpg");
        return camera;
    }

    /// <summary>Holds it open, its first picture there.</summary>
    private async Task<IOpenCamera> OpenAsync(PretendCamera camera)
    {
        var opening = camera.OpenAsync(SteadyMoment.After(TimeSpan.FromHours(1), _clock), CancellationToken.None);
        _clock.Advance(Pace);
        return await opening.WaitAsync(TimeSpan.FromSeconds(5));
    }
}
