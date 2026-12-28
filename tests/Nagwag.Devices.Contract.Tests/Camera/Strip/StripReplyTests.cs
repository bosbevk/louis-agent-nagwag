using Nagwag.Devices.Contract.Camera.Strip;

namespace Nagwag.Devices.Contract.Tests.Camera.Strip;

/// <summary>A strip that was put on has rows, and one that wasn't has none, so a reader never has to choose.</summary>
public class StripReplyTests
{
    /// <summary>An outcome at odds with its rows is refused.</summary>
    [TestCase(StripOutcome.PutOn, 0, 0)]
    [TestCase(StripOutcome.PutOn, 0, 1296)]
    [TestCase(StripOutcome.PutOn, 61, 0)]
    [TestCase(StripOutcome.PutOn, -1, 1296)]
    [TestCase(StripOutcome.SwitchedOff, 61, 1296)]
    [TestCase(StripOutcome.NotPutOn, 0, 1296)]
    public void AnOutcomeAtOddsWithItsRows_IsRefused(StripOutcome outcome, int stripRows, int photoRows) =>
        Assert.That(() => new StripReply(outcome, stripRows, photoRows), Throws.InstanceOf<ArgumentException>());

    /// <summary>One that was put on keeps both heights.</summary>
    [Test]
    public void AStripThatWasPutOn_KeepsBothHeights()
    {
        var strip = new StripReply(StripOutcome.PutOn, 61, 1296);

        Assert.That((strip.StripRows, strip.PhotoRows), Is.EqualTo((61, 1296)));
    }
}
