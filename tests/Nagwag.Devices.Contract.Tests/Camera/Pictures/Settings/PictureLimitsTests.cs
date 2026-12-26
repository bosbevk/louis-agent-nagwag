using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;

namespace Nagwag.Devices.Contract.Tests.Camera.Pictures.Settings;

/// <summary>A picture's limits hold a lens that is sent somewhere to its reach, and ask nothing of the rest.</summary>
public sealed class PictureLimitsTests
{
    /// <summary>The limits of a lens that reaches 5 dioptres, so they can't be taken for the Eye's own.</summary>
    private static readonly PictureLimits Limits = new(new LensReach(5));

    /// <summary>A lens sent as near as it reaches is allowed, and one sent nearer isn't.</summary>
    [TestCase(0, true)]
    [TestCase(5, true)]
    [TestCase(5.1, false)]
    [TestCase(-0.1, false)]
    public void APictureAtADistance_IsHeldToTheLensesReach(double lensDioptres, bool allowed) =>
        Assert.That(Limits.Allows(Asking(new PictureFocus.AtDistance(lensDioptres))), Is.EqualTo(allowed));

    /// <summary>A held lens and a search of the camera's own are always allowed, since neither names a place.</summary>
    [Test]
    public void APictureThatNamesNoDistance_IsAllowed()
    {
        var search = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Fast)
        {
            Window = new ViewArea(0.4, 0.4, 0.2, 0.2)
        };

        Assert.Multiple(() =>
        {
            Assert.That(Limits.Allows(PictureRequest.Usual), Is.True);
            Assert.That(Limits.Allows(Asking(search)), Is.True);
        });
    }

    /// <summary>The Eye's own lens may be sent as near as 10 dioptres, 10 cm, and no nearer.</summary>
    [Test]
    public void TheEyesOwnLens_ReachesTenDioptres() => Assert.Multiple(() =>
    {
        Assert.That(PictureLimits.Provisional.Allows(Asking(new PictureFocus.AtDistance(10))), Is.True);
        Assert.That(PictureLimits.Provisional.Allows(Asking(new PictureFocus.AtDistance(10.1))), Is.False);
    });

    /// <summary>A request for a picture with this focus.</summary>
    private static PictureRequest Asking(PictureFocus focus) => new() { Focus = focus };
}
