using Nagwag.Packs.Watch.Marks.Checking;

namespace Nagwag.Packs.Watch.Tests.Marks;

/// <summary>
/// A picture over a model's limits is made smaller by it, and its places are in the smaller picture's pixels. The rule
/// and the last two sizes are Anthropic's own, from
/// https://platform.claude.com/docs/en/build-with-claude/vision-coordinates and
/// https://platform.claude.com/docs/en/build-with-claude/vision.
/// </summary>
public sealed class SeenSizeTests
{
    private static readonly SeenLimits Standard = new(LongestSide: 1568, MostTokens: 1568);
    private static readonly SeenLimits High = new(LongestSide: 2576, MostTokens: 4784);

    /// <summary>A photo within both limits is seen as it is.</summary>
    [Test]
    public void APictureWithinTheLimits_IsSeenWhole() =>
        Assert.That(SeenSize.Of(2304, 1296, 1296, High), Is.EqualTo(new SeenSize(2304, 1296, 1296)));

    /// <summary>One over them is seen at the largest size of its own shape that fits, tall or wide.</summary>
    [TestCase(1075, 1520, 924, 1307)]
    [TestCase(1520, 1075, 1307, 924)]
    [TestCase(1920, 1080, 1456, 819)]
    public void APictureOverTheStandardLimits_IsSeenSmaller(int width, int height, int across, int down) =>
        Assert.That(SeenSize.Of(width, height, height, Standard), Is.EqualTo(new SeenSize(across, down, down)));

    /// <summary>The larger limits make a picture of the Eye's largest size smaller too.</summary>
    [Test]
    public void APictureOverTheHighLimits_IsSeenSmaller() =>
        Assert.That(SeenSize.Of(3840, 2160, 2160, High), Is.EqualTo(new SeenSize(2576, 1449, 1449)));

    /// <summary>A strip below the photo takes the same share of the smaller picture as of the one sent.</summary>
    [Test]
    public void TheStripOfAPictureSeenSmaller_IsSmallerWithIt()
    {
        var seen = SeenSize.Of(2304, 1357, 1296, Standard);

        Assert.That(seen.PhotoRows / seen.Height, Is.EqualTo(1296.0 / 1357).Within(1e-9));
    }
}
