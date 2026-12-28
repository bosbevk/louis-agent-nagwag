using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Reading;

/// <summary>
/// Pins every word of our own that goes out to have two pictures read, so a change to them is made on purpose. What a
/// program puts before them, the framework's principles, is held where the bench's chat is tested.
/// </summary>
public sealed class ReadingRequestSnapshotTests
{
    private const string GoldenFile = "tests/Nagwag.Packs.Watch.Tests/Reading/ReadingRequestSnapshot.md";

    private const string StripGoldenFile = "tests/Nagwag.Packs.Watch.Tests/Reading/ReadingRequestStripSnapshot.md";

    /// <summary>The instructions, then what the person's message holds, each on its own.</summary>
    [Test]
    public async Task WhatTheModelIsSent_MatchesTheGoldenFile()
    {
        var model = PretendModel.Saying("");

        await ReadingTry.ReadPicturesAsync(model, pictures: 2);

        var parts = model.Asks.SelectMany(ask => ask.Messages.Take(1).Select(message => $"# system\n\n{message.Text}")
            .Append("# user").Concat(ask.Shown()));
        Golden.Match(GoldenFile, string.Join("\n\n", parts));
    }

    /// <summary>
    /// A picture with a strip has our note before it, with how many of its rows are the strip's, and only that one.
    /// </summary>
    [Test]
    public async Task APictureWithAStrip_HasOurNoteBeforeIt()
    {
        var model = PretendModel.Saying("");
        var strip = new StripReply(StripOutcome.PutOn, 61, 1296);
        PictureToRead[] pictures = [new(ReadingTry.Jpeg(1), null), new(ReadingTry.Jpeg(2), strip)];
        var reader = new PictureReader(model, ReadingLimits.Default, TimeProvider.System);

        await ReadingTry.CatchFailureAsync(reader.ReadAsync(pictures, CancellationToken.None));

        Golden.Match(StripGoldenFile, string.Join("\n\n", model.Asks.SelectMany(ask => ask.Shown())));
    }
}
