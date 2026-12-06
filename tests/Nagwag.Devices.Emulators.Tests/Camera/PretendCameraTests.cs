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
}
