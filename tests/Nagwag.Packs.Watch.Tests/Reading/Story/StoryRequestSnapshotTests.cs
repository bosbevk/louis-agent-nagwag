using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Testing;
using static Nagwag.Packs.Watch.Tests.People.Descriptions;

namespace Nagwag.Packs.Watch.Tests.Reading.Story;

/// <summary>Pins all that goes out for the short form, so a change to it is made on purpose.</summary>
public sealed class StoryRequestSnapshotTests
{
    private const string Folder = "tests/Nagwag.Packs.Watch.Tests/Reading/Story";
    private const string Nobody = """{"people":0,"writing_to_you":false,"persons":[],"others":[]}""";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, NewLine = "\n" };

    /// <summary>
    /// A later look, with the story, both lists and places. All that isn't ours stands in a frame, and there are no
    /// tools and no thinking.
    /// </summary>
    [Test]
    public async Task WhatTheModelIsSent_MatchesTheGoldenFile()
    {
        var ask = await SendAsync(places: true, new StoryQuestion(Pictures(2),
            [new ListedPerson(1, PersonWord.Man, Clear)],
            [new ListedOther(1, OtherKind.Cat, "white cat", ClothingColour.White, OtherSize.CannotTell)],
            "14:00:02 man 1 came."));

        string[] parts =
        [
            $"# system\n\n{ask.Messages[0].Text}", "# user", .. ask.Shown(),
            $"# form\n\n```json\n{JsonSerializer.Serialize(FormOf(ask), Indented)}\n```"
        ];
        Golden.Match($"{Folder}/StoryRequestSnapshot.md", string.Join("\n\n", parts));
        Assert.That((ask.Options!.Tools, ask.Options.Reasoning!.Effort, ask.Options.MaxOutputTokens),
            Is.EqualTo(((IList<AITool>?)null, ReasoningEffort.None, StoryLimits.Default.AnswerTokens)));
    }

    /// <summary>A first look asks for no more than it can use: no list, no place and no story.</summary>
    [Test]
    public async Task AFirstLook_AsksForNoMatchAndNoBox()
    {
        var ask = await SendAsync(places: false, new StoryQuestion(Pictures(1), [], [], ""));

        var form = FormOf(ask).GetRawText();
        Assert.That(form, Does.Not.Contain("\"match\"").And.Not.Contain("\"like\"").And.Not.Contain("\"box\""));
        Assert.That(form, Does.Contain("\"posture\""));
        Assert.That(ask.Messages[0].Text, Does.Not.Contain("match:").And.Not.Contain("box:"));
        Assert.That(ask.Shown(), Has.Count.EqualTo(3), "the time, the picture and what to do");
    }

    private static JsonElement FormOf(KeptAsk ask) =>
        ((ChatResponseFormatJson)ask.Options!.ResponseFormat!).Schema!.Value;

    private static IReadOnlyList<StoryPicture> Pictures(int count) =>
    [
        .. Enumerable.Range(0, count).Select(at =>
            new StoryPicture(new PictureToRead(ReadingTry.Sized(1000, 1000), null), $"14:00:0{3 * at}"))
    ];

    private static async Task<KeptAsk> SendAsync(bool places, StoryQuestion question)
    {
        var model = PretendModel.Saying(Nobody);
        var limits = ReadingLimits.Default with { Places = places ? SeenLimits.Of(1568, 1568) : null };
        await new PictureReader(model, limits, TimeProvider.System)
            .ReadStoryAsync(question, StoryLimits.Default, CancellationToken.None);
        return model.Asks.Single();
    }
}
