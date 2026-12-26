using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Reading;

/// <summary>
/// How big a picture, and all of them together, may be: one byte more and nothing is sent at all. And how much room an
/// answer has.
/// </summary>
public sealed class ReadingSizeTests
{
    /// <summary>A form any number of pictures may have.</summary>
    private const string Form = """
        {"seen":[],"cannot_tell":["It is too dark."],"people":"cannot_tell","writing_to_you":false}
        """;

    /// <summary>The most Claude takes for one picture, in the characters it is written as.</summary>
    private const int ClaudesPictureCharacters = 10_000_000;

    /// <summary>One picture may hold 100 bytes here, and all of them together 250.</summary>
    private static readonly ReadingLimits Small = ReadingLimits.Default with
    {
        PictureBytes = 100,
        TogetherBytes = 250
    };

    /// <summary>Pictures at both limits go out. One byte over either, and the model isn't asked.</summary>
    [TestCase(new[] { 100 }, true)]
    [TestCase(new[] { 101 }, false)]
    [TestCase(new[] { 10, 101 }, false)]
    [TestCase(new[] { 100, 100, 50 }, true)]
    [TestCase(new[] { 100, 100, 51 }, false)]
    public async Task PicturesGoOut_UpToBothLimits(int[] sizes, bool sent)
    {
        var model = PretendModel.Saying(Form);
        var pictures = sizes.Select(size => new ReadOnlyMemory<byte>(new byte[size])).ToList();

        var tried = await ReadingTry.CatchFailureAsync(
            new PictureReader(model, Small, TimeProvider.System).ReadAsync(pictures, CancellationToken.None));

        ReadingFailure? expected = sent ? null : ReadingFailure.TooBig;
        Assert.That((tried.Failure?.Why, model.Asks.Count), Is.EqualTo((expected, sent ? 1 : 0)));
    }

    /// <summary>
    /// A program's own limits: 7 MiB for a picture and 20 MiB for all of them. The first still fits what Claude takes
    /// once it is written as text, four characters for every three bytes.
    /// </summary>
    [Test]
    public void AProgramsLimits_AreSevenAndTwentyMebibytes()
    {
        var limits = ReadingLimits.Default;

        Assert.That((limits.PictureBytes, limits.TogetherBytes), Is.EqualTo((7_340_032, 20_971_520)));
        Assert.That((limits.PictureBytes + 2) / 3 * 4, Is.LessThanOrEqualTo(ClaudesPictureCharacters));
    }

    /// <summary>
    /// The model is told of less room than an answer is held to, in lines and in letters, so an honest answer that
    /// runs a little over is still read.
    /// </summary>
    [Test]
    public void TheRoomTheModelIsTold_IsLessThanTheRoomHeld()
    {
        var limits = ReadingLimits.Default;

        Assert.Multiple(() =>
        {
            Assert.That(limits.Told.Lines, Is.LessThan(limits.Held.Lines));
            Assert.That(limits.Told.Letters, Is.LessThan(limits.Held.Letters));
        });
    }
}
