using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Messages.Reader;
using Nagwag.Packs.Watch.Messages.Reader.Holes;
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
        var ask = await SendAsync(isLater, strip: null);
        var form = ((ChatResponseFormatJson)ask.Options!.ResponseFormat!).Schema!.Value;
        string[] parts =
        [
            $"# system\n\n{ask.Messages[0].Text}", "# user", .. ask.Shown(),
            $"# form\n\n```json\n{JsonSerializer.Serialize(form, Indented)}\n```"
        ];
        Golden.Match($"{Folder}/{golden}", string.Join("\n\n", parts));
    }

    /// <summary>
    /// Our note on a strip goes once, right before the picture, with people listed or not, and nothing else changes.
    /// </summary>
    [Test]
    public async Task APictureWithAStrip_HasOurNoteRightBeforeIt([Values] bool isLater)
    {
        var plain = await SendAsync(isLater, strip: null);
        var ask = await SendAsync(isLater, new StripReply(StripOutcome.PutOn, 61, 1296));

        var rows = new StripNoteHoles(61, 1357);
        var note = MessageText.Format(ReaderMessage.StripNote, rows);
        var before = plain.Shown();
        Assert.Multiple(() =>
        {
            Assert.That(before[1], Does.StartWith("image/jpeg"), "the picture stands after its number");
            Assert.That(ask.Shown(), Is.EqualTo(before.Take(1).Append(note).Concat(before.Skip(1))));
            Assert.That(ask.Messages[0].Text, Is.EqualTo(plain.Messages[0].Text));
        });
    }

    /// <summary>The request for a picture with this strip or none, and for a later one with people listed.</summary>
    private static async Task<KeptAsk> SendAsync(bool isLater, StripReply? strip)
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
            .ReadLookAsync(new PictureToRead(ReadingTry.Jpeg(1), strip), listed, CancellationToken.None);
        return model.Asks.Single();
    }
}
