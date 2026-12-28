using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Testing;
using static Nagwag.Packs.Watch.Tests.People.Descriptions;

namespace Nagwag.Packs.Watch.Tests.Reading.People;

/// <summary>
/// Pins all that goes out to have a picture read with its people listed, the form too, so a change to it is made on
/// purpose.
/// </summary>
public sealed class PeopleRequestSnapshotTests
{
    private const string Folder = "tests/Nagwag.Packs.Watch.Tests/Reading/People";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, NewLine = "\n" };

    /// <summary>The first picture of a chat, and a later one with people to hold its own against.</summary>
    [TestCase(false, "FirstLookSnapshot.md")]
    [TestCase(true, "LaterLookSnapshot.md")]
    public async Task WhatTheModelIsSent_MatchesTheGoldenFile(bool isLater, string golden)
    {
        ListedPerson[] listed = isLater
            ?
            [
                new(1, PersonWord.Man, Clear), new(2, PersonWord.Woman, Other),
                new(5, PersonWord.Person, Unknown with { Hat = Clear.Hat, Carries = Clear.Carries })
            ]
            : [];
        var model = PretendModel.Saying(
            """{"seen":[],"cannot_tell":["everything"],"people":"none","writing_to_you":false,"persons":[]}""");

        await new PictureReader(model, ReadingLimits.Default, TimeProvider.System)
            .ReadLookAsync(ReadingTry.Jpeg(1), listed, CancellationToken.None);

        var ask = model.Asks.Single();
        var form = ((ChatResponseFormatJson)ask.Options!.ResponseFormat!).Schema!.Value;
        string[] parts =
        [
            $"# system\n\n{ask.Messages[0].Text}", "# user", .. ask.Shown(),
            $"# form\n\n```json\n{JsonSerializer.Serialize(form, Indented)}\n```"
        ];
        Golden.Match($"{Folder}/{golden}", string.Join("\n\n", parts));
    }
}
