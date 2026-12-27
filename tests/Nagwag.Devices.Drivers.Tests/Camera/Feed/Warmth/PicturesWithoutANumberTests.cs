namespace Nagwag.Devices.Drivers.Tests.Camera.Feed.Warmth;

/// <summary>
/// An open camera gives a picture every half second, so its warmth is known every half second too. When 5 seconds of
/// pictures bring no number that counts, nobody can tell how warm it is, and it closes.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class PicturesWithoutANumberTests
{
    /// <summary>How long pictures may come without a number.</summary>
    private static readonly TimeSpan FiveSeconds = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Its pictures bring no number at all, or a number no camera can have. It closes 5 seconds after the first of
    /// them, or after the last that did have one, and a caller's own picture among them changes nothing.
    /// </summary>
    [Test]
    public async Task FiveSecondsWithoutANumber_CloseIt([Values(null, -20.0)] double? instead,
        [Values] bool beganWithANumber, [Values] bool someoneAsks)
    {
        var bench = new FeedBench();
        var feed = await OpenCameraWatch.OpenSayingAsync(bench, beganWithANumber ? 40 : instead);
        feed.SetSensorCelsius(instead);

        var asked = someoneAsks ? bench.AskAsync() : null;
        var closing = await OpenCameraWatch.TimeToItsClosingAsync(bench, FiveSeconds * 2);
        await OpenCameraWatch.AssertGoneAsync(bench);
        var photo = await CameraBench.OutcomeOfAsync(bench.AskAsync());

        Assert.Multiple(() =>
        {
            Assert.That(closing, Is.EqualTo((TimeSpan?)FiveSeconds));
            Assert.That(asked is null || asked.IsCompletedSuccessfully, Is.True, "the caller's own picture");
            Assert.That((photo, bench.Stills.StillsStarted), Is.EqualTo(((Exception?)null, 1)));
        });
        OpenCameraWatch.AssertNothingWentWrong(bench);
    }

    /// <summary>One number after 4 seconds gives it 5 more, from that number on.</summary>
    [Test]
    public async Task ANumberInBetween_BeginsTheFiveSecondsAnew()
    {
        var bench = new FeedBench();
        var feed = await OpenCameraWatch.OpenSayingAsync(bench, celsius: null);

        var early = await OpenCameraWatch.TimeToItsClosingAsync(bench, TimeSpan.FromSeconds(3.5));
        feed.SetSensorCelsius(40);
        early ??= await OpenCameraWatch.TimeToItsClosingAsync(bench, FeedBench.Pace);
        feed.SetSensorCelsius(null);
        var closing = await OpenCameraWatch.TimeToItsClosingAsync(bench, FiveSeconds * 2);

        Assert.That((early, closing), Is.EqualTo(((TimeSpan?)null, (TimeSpan?)FiveSeconds)));
    }
}
