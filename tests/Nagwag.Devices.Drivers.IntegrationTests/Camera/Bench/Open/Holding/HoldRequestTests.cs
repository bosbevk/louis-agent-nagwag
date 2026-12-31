namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Holding;

/// <summary>
/// The camera is held open only for a time somebody asked for, and its pictures are kept only when they asked for
/// that too.
/// </summary>
[Category("Integration")]
public sealed class HoldRequestTests
{
    /// <summary>With no minutes there is no hold.</summary>
    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    public void NoMinutes_AskForNothing(string? minutes) => Assert.That(Ask(minutes), Is.Null);

    /// <summary>Ten minutes to an hour can be held.</summary>
    [TestCase("10")]
    [TestCase("60")]
    public void MinutesInReach_AreHeld(string minutes) =>
        Assert.That(Ask(minutes)?.Length, Is.EqualTo(TimeSpan.FromMinutes(int.Parse(minutes))));

    /// <summary>Anything else is refused, and never taken for the nearest that would do.</summary>
    [TestCase("9")]
    [TestCase("61")]
    [TestCase("-10")]
    [TestCase("10.5")]
    [TestCase("an hour")]
    public void OtherMinutes_AreRefused(string minutes) =>
        Assert.That(() => Ask(minutes), Throws.ArgumentException);

    /// <summary>Only the one word keeps pictures.</summary>
    [TestCase(null, false)]
    [TestCase("no", false)]
    [TestCase("true", false)]
    [TestCase("yes", true)]
    public void Pictures_AreKeptOnTheWordAlone(string? word, bool areKept) =>
        Assert.That(Ask("10", word)?.KeepsPictures, Is.EqualTo(areKept));

    /// <summary>What these two variables ask for.</summary>
    private static HoldRequest? Ask(string? minutes, string? pictures = null) =>
        HoldRequest.From(name => name == HoldRequest.MinutesVariable ? minutes : pictures);
}
