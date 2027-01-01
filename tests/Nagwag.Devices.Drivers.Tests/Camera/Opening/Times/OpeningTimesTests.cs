using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Opening.Times;

/// <summary>
/// Each opening of the camera is noted once: when it began, and how long its picture and its light took.
/// </summary>
public sealed class OpeningTimesTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>
    /// A black picture, one in a light that still settles and two in settled light: one note, with the time of the
    /// second as the first one given, and of the third as the settled one.
    /// </summary>
    [Test]
    public async Task AnOpening_IsNotedOnce_OnceItsLightHasSettled()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var began = rig.Clock.GetUtcNow();
        var opening = rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None);
        var feed = await rig.NextFeedAsync();
        feed.SetLight(hasSettled: false, brightness: 0);
        await rig.SendNextAsync();
        feed.SetLight(hasSettled: false, brightness: 0.1);
        await rig.SendNextAsync();
        var held = await opening.WaitAsync(Patience);
        var early = Openings(rig);
        feed.SetLight(hasSettled: true, brightness: 0.1);
        await rig.SendNextAsync();
        await rig.SendNextAsync();
        await held.LetGoAsync(LetGoWhy.Asked).WaitAsync(Patience);

        Assert.That(early, Is.Empty);
        Assert.That(Openings(rig),
            Is.EqualTo(new[] { new CameraOpening(began, FeedBench.Pace * 2, FeedBench.Pace * 3) }));
    }

    /// <summary>One that ends before its light settled is noted at its end, without a time for that.</summary>
    [Test]
    public async Task OneThatEndsBeforeItsLightSettled_IsNotedAtItsEnd()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var began = rig.Clock.GetUtcNow();
        var opening = rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None);
        (await rig.NextFeedAsync()).SetLight(hasSettled: false, brightness: 0.1);
        await rig.SendNextAsync();
        var held = await opening.WaitAsync(Patience);

        await held.LetGoAsync(LetGoWhy.Asked).WaitAsync(Patience);

        Assert.That(Openings(rig), Is.EqualTo(new[] { new CameraOpening(began, FeedBench.Pace, null) }));
    }

    /// <summary>
    /// One that is called off before its first picture is noted with no times, and a refusal not at all.
    /// </summary>
    [Test]
    public async Task OneThatIsCalledOff_IsNoted_AndARefusalIsNot()
    {
        await using var rig = await OpeningDriverRig.RestedAsync();
        var began = rig.Clock.GetUtcNow();
        using var leaving = new CancellationTokenSource();
        var opening = rig.Opener.OpenAsync(rig.FarOff, leaving.Token);
        await rig.NextFeedAsync();
        await leaving.CancelAsync();
        await CameraBench.OutcomeOfAsync(opening);

        var refused = await CameraBench.OutcomeOfAsync(rig.Opener.OpenAsync(rig.FarOff, CancellationToken.None));

        Assert.That(refused, Is.Not.Null);
        Assert.That(Openings(rig), Is.EqualTo(new[] { new CameraOpening(began, null, null) }));
    }

    private static CameraOpening?[] Openings(OpeningDriverRig rig) =>
        [.. rig.Bench.Journal.Notes.Where(note => note.Finding is CameraFinding.Opened).Select(note => note.Opening)];
}
