using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Emulators.Tests.Camera;

/// <summary>
/// The pretend camera starts straight ahead and faces whatever angle it was last turned to.
/// </summary>
public class PretendCameraTests
{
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
}
