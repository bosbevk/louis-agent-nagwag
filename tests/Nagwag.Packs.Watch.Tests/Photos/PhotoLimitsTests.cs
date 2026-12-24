using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Tests.Photos;

/// <summary>The two limits a program takes a photo with.</summary>
public sealed class PhotoLimitsTests
{
    /// <summary>
    /// A reply may hold 16 MiB, since the largest picture a camera may take is 8 MiB and travels as about 11.
    /// </summary>
    [Test]
    public void AReply_MayHoldSixteenMebibytes() =>
        Assert.That(PhotoLimits.Default.ReplyBytes, Is.EqualTo(16_777_216));

    /// <summary>A photo may take 30 seconds in all.</summary>
    [Test]
    public void APhoto_MayTakeThirtySeconds() =>
        Assert.That(PhotoLimits.Default.Time, Is.EqualTo(TimeSpan.FromSeconds(30)));
}
