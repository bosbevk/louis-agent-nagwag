using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Awake.Signs;
using Nagwag.Bench.Cli.Telling.Drawing;
using Nagwag.Bench.Cli.Tests.Telling;
using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Bench.Cli.Tests.Awake.Signs;

/// <summary>What the person reads of lost photos: how many, and why, in plain words.</summary>
public sealed class LossWordsTests
{
    /// <summary>
    /// Each line has its number and its reason, and one nobody can count says so. It stands in the chat as something
    /// that went wrong, at the time it is told.
    /// </summary>
    [TestCase(LossCause.Network, 3, 12, "3 photos were lost: the network was away for 12 seconds.")]
    [TestCase(LossCause.Network, 1, 0.6, "1 photo was lost: the network was away for a second.")]
    [TestCase(LossCause.Network, 0, 0, "Photos may be missing: the network was away.")]
    [TestCase(LossCause.DiskFull, 8, 0, "8 photos were lost: the disk was full.")]
    [TestCase(LossCause.EyeFull, 2, 0, "2 photos were lost: the Eye's memory was full.")]
    [TestCase(LossCause.EyeRestarted, 0, 0, "Photos may be missing: the Eye started again at 18:00.")]
    public void EachLoss_HasItsWords(LossCause cause, long photos, double away, string line)
    {
        var clock = new FakeTimeProvider(ToldLinesRig.Began);
        var loss = new PhotoLoss(cause, photos, clock.GetUtcNow(), TimeSpan.FromSeconds(away));

        clock.Advance(TimeSpan.FromSeconds(5));
        var told = new LossWords(clock).Write(loss);

        Assert.That((told.Words, told.Voice), Is.EqualTo(($"18:00:05  {line}", ChatVoice.Wrong)));
    }

    /// <summary>Every reason there is has words of its own.</summary>
    [Test]
    public void NoTwoReasons_ReadTheSame()
    {
        var clock = new FakeTimeProvider(ToldLinesRig.Began);
        var words = new LossWords(clock);
        var lines = Enum.GetValues<LossCause>()
            .Select(cause => words.Write(PhotoLoss.Of(cause, clock.GetUtcNow())).Words);

        Assert.That(lines, Is.Unique);
    }
}
