using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Reading;

/// <summary>Pins every word a model is sent to read two pictures, so a change to them is made on purpose.</summary>
public sealed class ReadingRequestSnapshotTests
{
    private const string GoldenFile = "tests/Nagwag.Packs.Watch.Tests/Reading/ReadingRequestSnapshot.md";

    /// <summary>The instructions, then what the person's message holds, each on its own.</summary>
    [Test]
    public async Task WhatTheModelIsSent_MatchesTheGoldenFile()
    {
        var model = PretendModel.Saying("");

        await ReadingTry.WithAsync(model, pictures: 2);

        var parts = model.Asks.SelectMany(ask => ask.Messages.Take(1).Select(message => $"# system\n\n{message.Text}")
            .Append("# user").Concat(ask.Shown()));
        Golden.Match(GoldenFile, string.Join("\n\n", parts));
    }
}
