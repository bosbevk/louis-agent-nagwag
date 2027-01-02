using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Service.Settings.Feed;
using Nagwag.Devices.Service.Settings.Stills;

namespace Nagwag.Devices.Service.Tests.Settings.Feed;

/// <summary>
/// The open camera is off unless its key turns it on, in the program's file and in the code alike, and a setting it
/// can't take is refused by its key.
/// </summary>
public sealed class CameraFeedOptionsTests
{
    /// <summary>
    /// The camera isn't kept open, would take two pictures a second and has 20 seconds, with no key at all and in the
    /// file the program ships.
    /// </summary>
    [Test]
    public void AsShipped_TheCameraIsNotKeptOpen()
    {
        var shipped = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json")).Build()
            .GetRequiredSection(CameraFeedOptions.Section).Get<CameraFeedOptions>();

        var expected = new CameraFeedOptions
        {
            KeepOpen = false,
            PicturesPerSecond = 2,
            OpeningDeadline = TimeSpan.FromSeconds(20)
        };
        Assert.Multiple(() =>
        {
            Assert.That(new CameraFeedOptions(), Is.EqualTo(expected), "in the code");
            Assert.That(shipped, Is.EqualTo(expected), "in the file");
        });
    }

    /// <summary>The pace set reaches the driver, beside the still's own numbers.</summary>
    [Test]
    public void ThePace_ReachesTheDriver_BesideTheStillsNumbers()
    {
        var still = new StillSettings { Quality = 80 };

        var settings = new CameraFeedOptions { PicturesPerSecond = 4 }.ToSettings(still);

        Assert.That(settings, Is.EqualTo(new FeedSettings(still) { PicturesPerSecond = 4 }));
    }

    /// <summary>A key under the section that no setting has is refused, naming it.</summary>
    [Test]
    public void AnUnknownKey_IsRefused_NamingIt()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection([new("CameraFeed:KeptOpen", "True")]).Build());
        CameraFeedOptions.AddTo(services);
        using var provider = services.BuildServiceProvider();

        Assert.That(() => provider.GetRequiredService<IOptions<CameraFeedOptions>>().Value,
            Throws.InvalidOperationException.With.Message.Contains("KeptOpen"));
    }

    /// <summary>Both ends of the pace pass, and a step past either is refused, whether or not it is in use.</summary>
    [TestCase(1, false, "CameraFeed:PicturesPerSecond")]
    [TestCase(2, true, null)]
    [TestCase(10, true, null)]
    [TestCase(11, true, "CameraFeed:PicturesPerSecond")]
    public void APaceOutsideItsRange_IsRefused(int pace, bool isOpen, string? key) =>
        AssertRefusal(new CameraFeedOptions { KeepOpen = isOpen, PicturesPerSecond = pace }, new CameraStillOptions(),
            key);

    /// <summary>
    /// A photo wider or taller than the open camera's own picture is refused by the photo's key when it is to be kept
    /// open, and stays allowed for single photos.
    /// </summary>
    [TestCase(4608, 1296, true, "CameraStill:Width")]
    [TestCase(2304, 2592, true, "CameraStill:Height")]
    [TestCase(4608, 2592, false, null)]
    public void APhotoTooBigForAnOpenCamera_IsRefusedOnlyThere(int width, int height, bool isOpen, string? key) =>
        AssertRefusal(new CameraFeedOptions { KeepOpen = isOpen },
            new CameraStillOptions { Width = width, Height = height }, key);

    /// <summary>A camera that stays on needs fast photos, and those a camera that may be kept open.</summary>
    [TestCase(true, true, null)]
    [TestCase(true, false, "CameraFeed:AlwaysOn")]
    [TestCase(false, true, "CameraFeed:KeepOpen")]
    public void ACameraThatStaysOn_NeedsTheOtherTwo(bool keepOpen, bool fastPhotos, string? key) =>
        AssertRefusal(new CameraFeedOptions { KeepOpen = keepOpen, FastPhotos = fastPhotos, AlwaysOn = true },
            new CameraStillOptions(), key);

    /// <summary>A deadline the clock can't make is refused by its key.</summary>
    [Test]
    public void ADeadlineOfNothing_IsRefused() =>
        AssertRefusal(new CameraFeedOptions { OpeningDeadline = TimeSpan.Zero }, new CameraStillOptions(),
            "CameraFeed:OpeningDeadline");

    /// <summary>Fails unless these settings are refused with this key, or pass when there is none.</summary>
    private static void AssertRefusal(CameraFeedOptions feed, CameraStillOptions still, string? key)
    {
        var result = new CameraFeedOptionsValidator(Options.Create(still)).Validate(Options.DefaultName, feed);

        if (key is null)
            Assert.That(result.Failures, Is.Null);
        else
            Assert.That(result.Failures, Has.Exactly(1).Contains(key));
    }
}
