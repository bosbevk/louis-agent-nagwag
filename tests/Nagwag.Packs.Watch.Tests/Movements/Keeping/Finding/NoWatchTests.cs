using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Waking.Following.Packets.Streamed;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;

namespace Nagwag.Packs.Watch.Tests.Movements.Keeping.Finding;

/// <summary>
/// Where the AI isn't woken no burst ever has a line. The person finder gets each photo all the same, and the end of
/// the chat has them in a line of its own.
/// </summary>
public sealed class NoWatchTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    /// <summary>One photo opens by itself and one is asked for. Both are looked at, and told of once.</summary>
    [Test]
    public async Task APhotoByItself_AndOneAskedFor_AreLookedAt_AndInALine()
    {
        await using var rig = new EventPhotosRig();
        var finder = new PretendSpotter(TimeProvider.System);
        var passed = new PassedPhotos();
        passed.FindWith(new FittedSpotter(finder, SpotLimits.Default));
        rig.Move();
        await rig.UntilUsedAsync(1);

        Assert.That(rig.Came, Has.Count.EqualTo(1));
        passed.Finder!.Add(rig.Came.Single(), isNews: false);
        passed.KeepAskedFor(new EyePhoto(new byte[] { 2 }, "") { CaptureSequence = 2 });
        var count = passed.Finder.EndMovement();
        await count.Done.WaitAsync(Patience);
        var log = new KeptLog<BurstLog>();
        new BurstLog(log).WriteRest(count);
        new BurstLog(log).WriteRest(passed.Finder.EndMovement());

        Assert.That(finder.Asked, Has.Count.EqualTo(2));
        Assert.That(log.Lines.Single().Text, Does.StartWith("At the end, photos that came in after the last burst or " +
            "with none: 2, looked at by the person finder: 2, not looked at: 0. "));
    }

    /// <summary>A watch has a finder of its own, which goes on. Without a spotter there is none.</summary>
    [Test]
    public void AFinderThatIsThere_Stays()
    {
        var passed = new PassedPhotos();
        passed.FindWith(null);
        Assert.That(passed.Finder, Is.Null);

        passed.FindWith(new FittedSpotter(new PretendSpotter(TimeProvider.System), SpotLimits.Default));
        var first = passed.Finder;
        passed.FindWith(new FittedSpotter(new PretendSpotter(TimeProvider.System), SpotLimits.Default));

        Assert.That(first, Is.Not.Null);
        Assert.That(passed.Finder, Is.SameAs(first));
    }

    /// <summary>A photo that quiet came before is shown to nobody and goes nowhere.</summary>
    [Test]
    public async Task APhotoThatQuietCameBefore_IsNotHandedOn()
    {
        await using var rig = new EventPhotosRig();
        rig.Camera = _ =>
        {
            rig.Photos.SetQuiet(true);
            return Task.FromResult(EventPhotosRig.APhoto);
        };
        rig.Move();

        await rig.UntilAsync(() => rig.Asked == 1 && rig.Log.Lines.Count > 0, "Quiet in the log");

        Assert.That(rig.Came, Is.Empty);
    }
}
