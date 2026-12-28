using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Devices.Contract.Tests.Camera.Pictures;

/// <summary>
/// A picture that is asked for with nothing of its own keeps the lens held, shows the whole view and changes neither
/// its light nor its finish.
/// </summary>
public sealed class PictureRequestTests
{
    /// <summary>The usual picture holds the lens, and so does a new request that sets nothing.</summary>
    [Test]
    public void ARequestThatSetsNothing_HoldsTheLens() => Assert.Multiple(() =>
    {
        Assert.That(PictureRequest.Usual.Focus, Is.EqualTo(new PictureFocus.Held()));
        Assert.That(new PictureRequest().Focus, Is.EqualTo(new PictureFocus.Held()));
    });

    /// <summary>A request that sets nothing shows all of the view, as bright and as sharp as usual.</summary>
    [Test]
    public void ARequestThatSetsNothing_ShowsTheWholeViewAsUsual()
    {
        var usual = PictureRequest.Usual;

        Assert.That((usual.Framing.Area, usual.Framing.Width, usual.Light.Ev, usual.Finish.Sharpness),
            Is.EqualTo(((ViewArea?)null, (int?)null, 0d, 1d)));
    }
}
