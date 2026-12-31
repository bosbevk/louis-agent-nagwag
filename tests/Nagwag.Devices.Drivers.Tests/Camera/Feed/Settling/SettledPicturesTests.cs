using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Drivers.Camera.Feed.State;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Settling;

/// <summary>
/// The first pictures of an opening are held back until the camera says that the light has settled, and then only those
/// in that same light go out. After 2 s without that word each goes out as it comes, marked.
/// </summary>
public sealed class SettledPicturesTests
{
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
    /// The held pictures within a quarter of the settled light go out before the settled one, oldest first, and those
    /// darker, brighter or without a number go to nobody.
    /// </summary>
    [Test]
    public void OnceTheLightSettles_ThePicturesInThatLight_GoOutInOrder()
    {
        foreach (double? light in new double?[] { 749, 750, null, 1250, 1251 })
            Assert.That(Send(light), Is.Empty);

        var given = Send(1000, hasSettled: true);

        Assert.That(given.Select(one => one.Picture.Light), Is.EqualTo(new double?[] { 750, 1250, 1000 }));
        Assert.That(given.Select(one => one.Still.IsLightUnsettled), Is.All.False);
    }

    /// <summary>A settled light that the camera gave no number of lets only its own picture out.</summary>
    [Test]
    public void ASettledLightWithNoNumber_LetsOnlyItsOwnPictureOut()
    {
        Send(1000);

        Assert.That(Send(null, hasSettled: true), Has.Count.EqualTo(1));
    }

    /// <summary>
    /// Once settled, every picture goes out as it comes and unmarked, also when the camera looks for the light again.
    /// </summary>
    [Test]
    public void OnceSettled_NothingIsHeldBackAgain()
    {
        Send(1000, hasSettled: true);
        _clock.Advance(TimeSpan.FromMinutes(1));

        var given = Send(5);

        Assert.That(given.Single().Still.IsLightUnsettled, Is.False);
    }

    /// <summary>
    /// At 2 s from the first picture and not a tick sooner the newest goes out marked, and so does each after it, until
    /// the camera's word comes. None of the older ones ever does.
    /// </summary>
    [Test]
    public void AfterTwoSeconds_TheNewestGoesOutMarked_UntilTheLightSettles()
    {
        Send(1);
        _clock.Advance(TimeSpan.FromSeconds(2) - TimeSpan.FromTicks(1));
        Assert.That(Send(2), Is.Empty);
        _clock.Advance(TimeSpan.FromTicks(1));

        var late = Send(3);
        var later = Send(4);
        var settled = Send(4, hasSettled: true);

        Assert.Multiple(() =>
        {
            Assert.That(late.Select(one => (one.Picture.Light, one.Still.IsLightUnsettled)),
                Is.EqualTo(new[] { ((double?)3, true) }));
            Assert.That(later.Single().Still.IsLightUnsettled, Is.True);
            Assert.That(settled.Single().Still.IsLightUnsettled, Is.False);
        });
    }

    /// <summary>At most ten pictures are held, and at most 8 MiB of them, the newest ones.</summary>
    [TestCase(1, 10)]
    [TestCase(3 * 1024 * 1024, 2)]
    [TestCase(4 * 1024 * 1024, 2)]
    public void NoMoreAreHeld_ThanFit(int bytes, int most)
    {
        for (int number = 0; number < 30; number++) Send(1000 + number, bytes: bytes);

        var given = Send(1000, hasSettled: true);

        Assert.That(given, Has.Count.EqualTo(most + 1));
        Assert.That(given[0].Picture.Light, Is.EqualTo(1000 + 30 - most), "an older one was kept over a newer");
    }

    /// <summary>A picture of this light comes now, and these go out.</summary>
    private IReadOnlyList<ArrivedPicture> Send(double? light, bool hasSettled = false, int bytes = 1)
    {
        var picture = new FeedPicture(new byte[bytes], _clock.GetTimestamp())
        {
            Light = light,
            HasLightSettled = hasSettled
        };
        return _settled.Take(new ArrivedPicture(picture, new CameraStill(picture.Jpeg, null, PictureReading.NotSaid)));
    }
}
