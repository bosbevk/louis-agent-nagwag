using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Testing;
using static Nagwag.Packs.Watch.Tests.People.Descriptions;

namespace Nagwag.Packs.Watch.Tests.Reading.People.Places;

/// <summary>
/// Pins all that goes out to a model that gives places, the form too: the first picture of a chat, and a later one with
/// a strip under it and somebody to hold its people against.
/// </summary>
public sealed class PlacedRequestSnapshotTests
{
    private const string Folder = "tests/Nagwag.Packs.Watch.Tests/Reading/People/Places";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, NewLine = "\n" };

    /// <summary>What goes out is what the golden file holds.</summary>
    [TestCase(false, "FirstPlacedSnapshot.md")]
    [TestCase(true, "LaterPlacedSnapshot.md")]
    public async Task WhatTheModelIsSent_MatchesTheGoldenFile(bool isLater, string golden)
    {
        var ask = await SendAsync(isLater);
        var form = ((ChatResponseFormatJson)ask.Options!.ResponseFormat!).Schema!.Value;
        string[] parts =
        [
            $"# system\n\n{ask.Messages[0].Text}", "# user", .. ask.Shown(),
            $"# form\n\n```json\n{JsonSerializer.Serialize(form, Indented)}\n```"
        ];

        Assert.That(ask.Words(), Does.Contain($"2304 wide and {(isLater ? 1357 : 1296)} high"));
        Golden.Match($"{Folder}/{golden}", string.Join("\n\n", parts));
    }

    /// <summary>A picture the model makes smaller has the size it sees, in which its places are read.</summary>
    [Test]
    public async Task ALargerPicture_HasTheSizeTheModelSees()
    {
        var ask = await SendAsync(isLater: false, width: 4608, height: 2592);

        Assert.That(ask.Words(), Does.Contain("2576 wide and 1449 high"));
    }

    /// <summary>A model that says places in thousandths is told of those, and of no size.</summary>
    [Test]
    public async Task InThousandths_NoSizeIsTold()
    {
        var ask = await SendAsync(isLater: false, way: new Thousandths());

        Assert.That(ask.Words(), Does.Contain("thousandths of the whole picture")
            .And.Contain("from 0 at its top edge to 1000 at its bottom edge")
            .And.Not.Contain("pixel").And.Not.Contain("2304").And.Not.Contain("1296"));
    }

    /// <summary>The request for a picture of this size.</summary>
    private static async Task<KeptAsk> SendAsync(bool isLater, int width = 2304, int height = 1296,
        IPlaceWay? way = null)
    {
        var strip = isLater ? new StripReply(StripOutcome.PutOn, 61, height) : null;
        ListedPerson[] listed = isLater ? [new(1, PersonWord.Man, Clear)] : [];
        var model = PretendModel.Saying(
            """
            {"seen":[],"cannot_tell":["everything"],"people":"none","writing_to_you":false,"persons":[],"marks":[]}
            """);

        var limits = ReadingLimits.Default with { Places = way ?? new SeenLimits(2576, 4784) };
        await new PictureReader(model, limits, TimeProvider.System)
            .ReadLookAsync(new PictureToRead(ReadingTry.Sized(width, height + (strip?.StripRows ?? 0)), strip), listed,
                CancellationToken.None);
        return model.Asks.Single();
    }
}
