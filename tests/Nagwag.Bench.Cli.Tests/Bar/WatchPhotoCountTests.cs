using Nagwag.Bench.Cli.Bar;
using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Bench.Cli.Tests.Bar;

/// <summary>What the bar says of the watch's own count.</summary>
public sealed class WatchPhotoCountTests
{
    /// <summary>The watch's numbers and its last reason stand in the bar as they are.</summary>
    [TestCase(0, 0, null, false, "Spent: R0,42")]
    [TestCase(10, 0, null, false, "Spent: R0,42 · Photos: 10, none lost")]
    [TestCase(10, 3, LossCause.Network, false, "Spent: R0,42 · Photos lost: 3 of 10, 70% success (network)")]
    [TestCase(10, 3, LossCause.EyeFull, false, "Spent: R0,42 · Photos lost: 3 of 10, 70% success (Eye's memory full)")]
    [TestCase(10, 3, LossCause.Unknown, false, "Spent: R0,42 · Photos lost: 3 of 10, 70% success")]
    [TestCase(10, 3, LossCause.EyeRestarted, true, "Spent: R0,42 · Photos may be missing")]
    public void TheWatchsCount_StandsInTheBar(int taken, int lost, LossCause? cause, bool mayMissMore, string words)
    {
        var photos = new WatchPhotoCount(() => new PhotoCount(taken, lost, cause, mayMissMore));

        Assert.That(BarWords.Write("Spent: R0,42", photos.Read(), 120), Is.EqualTo(words));
    }

    /// <summary>The watch's photos that no look was given are in the bar too.</summary>
    [Test]
    public void PhotosNotLookedAt_StandInTheBar()
    {
        var photos = new WatchPhotoCount(() => new PhotoCount(155, 0, null, false) { NotLooked = 48 });

        Assert.That(BarWords.Write("Spent: R0,42", photos.Read(), 120),
            Is.EqualTo("Spent: R0,42 · Photos: 155, none lost, 48 not looked at"));
    }

    /// <summary>It is asked anew at each look, so the bar never shows an old count.</summary>
    [Test]
    public void EachLook_ReadsTheCountAnew()
    {
        var taken = 0;
        var photos = new WatchPhotoCount(() => new PhotoCount(++taken, 0, null, false));

        Assert.That((photos.Read().Taken, photos.Read().Taken), Is.EqualTo((1, 2)));
    }
}
