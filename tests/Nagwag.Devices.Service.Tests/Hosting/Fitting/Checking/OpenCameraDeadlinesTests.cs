using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Service.Hosting.Fitting.Checking;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Settings.Feed;
using Nagwag.Devices.Service.Settings.Stills;

namespace Nagwag.Devices.Service.Tests.Hosting.Fitting.Checking;

/// <summary>
/// The time an open camera has to prove itself outlasts everything a proof may take, added up, and the stop's outlasts
/// its program's ending, or the start is refused. A camera of single photos is held to neither.
/// </summary>
public sealed class OpenCameraDeadlinesTests
{
    /// <summary>
    /// The 2 s of the Pi's reading, the 5 s of the look, the opening and the 5 s of the ending reach the 20 s with an
    /// opening of 8 s, which is refused, and leave a tenth of a second with one of 7.9 s.
    /// </summary>
    [TestCase(7.9, true)]
    [TestCase(8.0, false)]
    public void AnOpeningThatFillsTheDeadline_IsRefused(double opening, bool passes)
    {
        var limits = new FeedLimits(TimeSpan.FromMilliseconds(120), TimeSpan.FromSeconds(2),
            TimeSpan.FromSeconds(opening), TimeSpan.FromSeconds(4));

        var result = ProofOf(new CameraFeedOptions { KeepOpen = true }, new CameraStillOptions(), limits);

        Assert.That(result.Succeeded, Is.EqualTo(passes));
    }

    /// <summary>The refusal names the setting, its value and how long a proof may take.</summary>
    [Test]
    public void ADeadlineOfNineteenSeconds_IsRefused_InTheseWords()
    {
        var options = new CameraFeedOptions { KeepOpen = true, OpeningDeadline = TimeSpan.FromSeconds(19) };

        var said = ProofOf(options, new CameraStillOptions(), FeedLimits.Provisional).Failures?.Single();

        Assert.That(said?.ReplaceLineEndings(" "), Is.EqualTo(
            """
            The setting CameraFeed:OpeningDeadline is 00:00:19, and a camera that is kept open may need up to 00:00:19
            to prove itself: the wait for the first reading of how warm the Pi is, the wait for an older camera program
            to go, the opening, and the ending of its program. The deadline must be longer than that, or a working
            camera would be marked down, so the device service did not start. Raise CameraFeed:OpeningDeadline.
            """.ReplaceLineEndings(" ")));
    }

    /// <summary>
    /// A camera too hot to open proves itself with a single photo, so a cold one of 11 s, which reaches the 20 s with
    /// its own waits, is refused too.
    /// </summary>
    [Test]
    public void ASinglePhotoThatFillsTheDeadline_IsRefusedToo()
    {
        var still = new CameraStillOptions { ColdTimeout = TimeSpan.FromSeconds(11) };

        var result = ProofOf(new CameraFeedOptions { KeepOpen = true }, still, FeedLimits.Provisional);

        Assert.That(result.Failed, Is.True);
    }

    /// <summary>A camera that isn't kept open passes with any deadline.</summary>
    [Test]
    public void ACameraOfSinglePhotos_IsHeldToNoOpening()
    {
        var options = new CameraFeedOptions { OpeningDeadline = TimeSpan.FromSeconds(1) };

        Assert.That(ProofOf(options, new CameraStillOptions(), FeedLimits.Provisional).Succeeded, Is.True);
    }

    /// <summary>
    /// The stop's deadline must be longer than the 5 s of the ending and the 2 s of the heat's watch, for a camera that
    /// is kept open alone.
    /// </summary>
    [TestCase(true, 7.0, false)]
    [TestCase(true, 7.1, true)]
    [TestCase(false, 7.0, true)]
    public void AStopThatTheEndingFills_IsRefused(bool isOpen, double deadline, bool passes)
    {
        var feed = Options.Create(new CameraFeedOptions { KeepOpen = isOpen });
        var stop = new OrderlyStopOptions { Deadline = TimeSpan.FromSeconds(deadline) };

        var result = new OpenCameraStopValidator(feed, RpicamLimits.Provisional).Validate(Options.DefaultName, stop);

        Assert.That(result.Succeeded, Is.EqualTo(passes));
    }

    /// <summary>What the check of a proof's deadline says of these settings and limits.</summary>
    private static ValidateOptionsResult ProofOf(CameraFeedOptions feed, CameraStillOptions still, FeedLimits limits) =>
        new OpenCameraProofValidator(Options.Create(still), RpicamLimits.Provisional, limits)
            .Validate(Options.DefaultName, feed);
}
