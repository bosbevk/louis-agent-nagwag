using Nagwag.Packs.Watch.Reading.Story.Going;

namespace Nagwag.Packs.Watch.Tests.Reading.Story.Going;

/// <summary>A model's guess at which way somebody goes is left out, and all else it says stays.</summary>
public sealed class WayWordsTests
{
    /// <summary>Only the way across goes, and only of whoever goes somewhere.</summary>
    [TestCase("walking to the left", "walking")]
    [TestCase("walks from left to right along the fence", "walks along the fence")]
    [TestCase("moving towards the right with a box", "moving with a box")]
    [TestCase("walking along the road", "walking along the road")]
    [TestCase("walking on the left", "walking on the left")]
    [TestCase("looking to the left", "looking to the left")]
    [TestCase("", "")]
    public void TheWayAcross_IsLeftOut(string words, string left) =>
        Assert.That(WayWords.LeaveOut(words), Is.EqualTo(left));

    /// <summary>Whoever goes or faces away shows no face, and whoever puts a thing away may.</summary>
    [TestCase("walk away from camera", true)]
    [TestCase("is running away", true)]
    [TestCase("stands facing away", true)]
    [TestCase("walking along the road", false)]
    [TestCase("puts the phone away", false)]
    [TestCase("", false)]
    public void WhoGoesAway_IsKnownByTheWords(string words, bool isAway) =>
        Assert.That(WayWords.GoesAway(words), Is.EqualTo(isAway));
}
