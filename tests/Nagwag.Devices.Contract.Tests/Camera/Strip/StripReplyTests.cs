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

    /// <summary>
    /// The rows come from outside. A strip is believed only when it has 128 rows at most, fewer than the photo above
    /// it, and the two fit in a JPEG.
    /// </summary>
    [TestCase(StripOutcome.PutOn, 1, 1296, true)]
    [TestCase(StripOutcome.PutOn, 128, 129, true)]
    [TestCase(StripOutcome.PutOn, 129, 1296, false)]
    [TestCase(StripOutcome.PutOn, 128, 128, false)]
    [TestCase(StripOutcome.PutOn, 61, 65474, true)]
    [TestCase(StripOutcome.PutOn, 61, 65475, false)]
    [TestCase(StripOutcome.PutOn, 61, int.MaxValue, false)]
    [TestCase(StripOutcome.SwitchedOff, 0, 0, false)]
    [TestCase(StripOutcome.NotPutOn, 0, 0, false)]
    public void OnlyAStripWeCanBelieve_IsUnderThePhoto(StripOutcome outcome, int stripRows, int photoRows,
        bool isUnder) =>
        Assert.That(new StripReply(outcome, stripRows, photoRows).IsUnderThePhoto(), Is.EqualTo(isUnder));
}
