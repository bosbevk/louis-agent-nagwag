using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Efforts;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Doing;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Reading.Efforts;

/// <summary>
/// The one effort a person set for every photo a model reads: each kind of reading asks with it, and has room for its
/// answer beside the thinking.
/// </summary>
public sealed class LookingEffortTests
{
    /// <summary>A real picture, since the first sight makes a smaller copy of it.</summary>
    private static readonly byte[] Photo = File.ReadAllBytes(
        RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));

    /// <summary>Every kind of reading there is, asked for as the program does.</summary>
    private static readonly IReadOnlyList<Func<PictureReader, ReasoningEffort, Task>> Reads =
    [
        (reader, _) => reader.ReadAsync(ReadingTry.Jpegs(1), CancellationToken.None),
        (reader, _) => reader.ReadLookAsync(ReadingTry.Jpegs(1)[0], [], CancellationToken.None),
        (reader, _) => reader.AskAsync(ReadingTry.Jpegs(1)[0], reader.QuestionFrom("What is that?")!,
            CancellationToken.None),
        (reader, effort) => reader.ReadStoryAsync(
            new StoryQuestion([new StoryPicture(ReadingTry.Jpegs(1)[0], "14:00:01")], [], [], "") { Effort = effort },
            StoryLimits.Default, CancellationToken.None),
        (reader, effort) => reader.ReadDoingAsync(Questions.About(6) with { Effort = effort }, Questions.Room,
            CancellationToken.None),
        (reader, effort) => reader.ReadFirstAsync(new PictureToRead(Photo, null), effort, CancellationToken.None)
    ];

    /// <summary>With an effort set each asks with it, and may answer more by what that thinking takes.</summary>
    [TestCase(ReasoningEffort.None)]
    [TestCase(ReasoningEffort.Low)]
    [TestCase(ReasoningEffort.High)]
    public async Task EveryReading_TakesTheEffort_WithRoomBesideIt(ReasoningEffort effort)
    {
        var usual = await AskAllAsync(null);
        var asked = await AskAllAsync(effort);

        Assert.That(asked.Select(ask => ask.Effort), Has.All.EqualTo(effort));
        Assert.That(asked.Zip(usual, (now, before) => now.Tokens - before.Tokens),
            Has.All.EqualTo(ThinkingRoom.TokensFor(effort)));
        Assert.That(ThinkingRoom.TokensFor(effort), effort is ReasoningEffort.None ? Is.Zero : Is.Positive);
    }

    /// <summary>With none set a photo that is asked for goes out with no word about thinking.</summary>
    [Test]
    public async Task WithNoneSet_APhotoAskedFor_SaysNothingOfThinking()
    {
        var asked = await AskAllAsync(null);

        Assert.That(asked.Take(3), Is.EqualTo(new[]
        {
            ((ReasoningEffort?)null, ReadingLimits.Default.AnswerTokens),
            (null, ReadingLimits.Default.AnswerTokensWithPeople),
            (null, ReadingLimits.Default.AnswerTokens)
        }));
    }

    /// <summary>What each kind of reading asks a model with, in their order.</summary>
    private static async Task<IReadOnlyList<(ReasoningEffort? Effort, int? Tokens)>> AskAllAsync(ReasoningEffort? set)
    {
        var model = PretendModel.Saying("");
        var reader = ReaderOf(model, set);
        foreach (var read in Reads) await TryAsync(read(reader, set ?? ReasoningEffort.None));

        return [.. model.Asks.Select(ask => (ask.Options?.Reasoning?.Effort, ask.Options?.MaxOutputTokens))];
    }

    /// <summary>A reader with this effort set.</summary>
    private static PictureReader ReaderOf(PretendModel model, ReasoningEffort? effort) =>
        new(model, ReadingLimits.Default with { Effort = effort }, TimeProvider.System);

    /// <summary>Waits for it. What the empty answer is read as doesn't matter here.</summary>
    private static async Task TryAsync(Task read)
    {
        try
        {
            await read;
        }
        catch (ReadingFailedException)
        {
            // The model was asked, which is all these tests look at.
        }
    }
}
