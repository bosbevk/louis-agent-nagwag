using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Drivers.Camera.Feed.State;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Settling;

/// <summary>
/// Whom each of an opening's pictures is for: until the light has settled only whoever holds the camera open gets them,
/// marked, and a nearly black one goes to nobody. That lasts 2 s at most.
/// </summary>
public sealed class SettledPicturesTests
{
    private const double Ordinary = 0.1;

    private FakeTimeProvider _clock = null!;
    private SettledPictures _settled = null!;

    /// <summary>An opening whose first picture hasn't come yet.</summary>
    [SetUp]
    public void Open()
    {
        _clock = new FakeTimeProvider();
        _settled = new SettledPictures(_clock);
    }

    /// <summary>
    /// Below one percent of white a picture is nearly black. One that doesn't say how bright it is isn't known to be.
    /// </summary>
    [TestCase(0.0, true)]
    [TestCase(0.0099, true)]
    [TestCase(0.01, false)]
    [TestCase(1.0, false)]
    [TestCase(null, false)]
    public void TheFirstPicture_IsForAHolder_UnlessItIsNearlyBlack(double? brightness, bool isBlack)
    {
        var first = Send(brightness);

        Assert.That(first.Fit, Is.EqualTo(isBlack ? PictureFit.NearlyBlack : PictureFit.Settling));
        Assert.That(first.Still.IsLightUnsettled, Is.True);
    }

    /// <summary>Once settled, every picture is for everybody and unmarked, however dark the place becomes.</summary>
    [Test]
    public void OnceSettled_EveryPictureIsGood()
    {
        PictureFit[] fits = [Send(0, hasSettled: true).Fit, Send(0).Fit];

        Assert.That(fits, Is.All.EqualTo(PictureFit.Good));
        Assert.That(Send(0).Still.IsLightUnsettled, Is.False);
    }

    /// <summary>
    /// At 2 s from the first picture, black as that was, and not a tick sooner, each is for everybody, and stays marked
    /// until the camera's word comes.
    /// </summary>
    [Test]
    public void AfterTwoSeconds_EachIsGood_AndMarkedUntilTheLightSettles()
    {
        Send(0);
        _clock.Advance(TimeSpan.FromSeconds(2) - TimeSpan.FromTicks(1));
        var early = Send(0);
        _clock.Advance(TimeSpan.FromTicks(1));

        ArrivedPicture[] late = [Send(0), Send(Ordinary), Send(Ordinary, hasSettled: true)];

        Assert.That(early.Fit, Is.EqualTo(PictureFit.NearlyBlack));
        Assert.That(late.Select(one => (one.Fit, one.Still.IsLightUnsettled)),
            Is.EqualTo(new[] { (PictureFit.Good, true), (PictureFit.Good, true), (PictureFit.Good, false) }));
    }

    /// <summary>A picture this bright comes now, and is judged.</summary>
    private ArrivedPicture Send(double? brightness, bool hasSettled = false)
    {
        var picture = new FeedPicture([1], _clock.GetTimestamp())
        {
            Brightness = brightness,
            HasLightSettled = hasSettled
        };
        return _settled.Judge(new ArrivedPicture(picture, new CameraStill(picture.Jpeg, null, PictureReading.NotSaid)));
    }
}
