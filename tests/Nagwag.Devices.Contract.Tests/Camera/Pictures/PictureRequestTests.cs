using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Devices.Contract.Tests.Camera.Pictures;

/// <summary>A picture that is asked for with nothing of its own keeps the lens held.</summary>
public sealed class PictureRequestTests
{
    /// <summary>The usual picture holds the lens, and so does a new request that sets nothing.</summary>
    [Test]
    public void ARequestThatSetsNothing_HoldsTheLens() => Assert.Multiple(() =>
    {
        Assert.That(PictureRequest.Usual.Focus, Is.EqualTo(new PictureFocus.Held()));
        Assert.That(new PictureRequest().Focus, Is.EqualTo(new PictureFocus.Held()));
    });
}
