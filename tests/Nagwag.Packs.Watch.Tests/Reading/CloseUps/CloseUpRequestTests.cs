using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Messages.Doing;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.Messages.Reader;
using Nagwag.Packs.Watch.Messages.Story;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Doing;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Reading.CloseUps;

/// <summary>What goes out when close-ups go along. The words were measured, so each letter is held.</summary>
public sealed class CloseUpRequestTests
{
    private const string Look =
        "A photo from a camera at a home, with close-ups of places in that same photo. The strip at the edge is the " +
        "camera's own writing. First judge every close-up by itself, then the whole photo. Answer with JSON: " +
        "closeups is a list with one word for each close-up, in order: \"person\", \"animal\", \"thing\" or " +
        "\"unclear\"; what is at most 12 words on who or what is there; people is how many people are in the whole " +
        "photo, or null when it is too dark or too blurred to tell.";

    private const string Packet =
        "Photos from a camera at a home, with close-ups of places in those same photos. The strip at the edge is the " +
        "camera's own writing. First judge every close-up by itself, then the photos. Answer with JSON: closeups is " +
        "a list with one word for each close-up, in order: \"person\", \"animal\", \"thing\" or \"unclear\"; what is " +
        "at most 12 words on who or what is there.";

    private const string Guess =
        " A detector guesses 'cat', 87% sure, 14% from the left, 48% from the top. It can be wrong:";

    /// <summary>In a look the whole photo comes first, then the close-up behind its guess, then the question.</summary>
    [Test]
    public async Task InALook_TheWordsGoOut_LetterForLetter()
    {
        var ask = await AskLookAsync(CloseUps(photo: null));

        var shown = ask.Shown();
        Assert.That(shown.Take(5), Is.EqualTo(new[]
        {
            "Picture 1, 14:00:00:", "The whole photo:", "image/jpeg FFD8FFE001FFD9", $"Close-up 1.{Guess}",
            "image/jpeg FFD8FFE007FFD9"
        }));
        Assert.That(shown[^1], Does.StartWith($"{Look}\n\n"));
        Assert.That(FieldsOf(ask).Take(3), Is.EqualTo(new[] { "closeups", "what", "people" }));
        Assert.That(FieldsOf(ask), Has.None.EqualTo("somebody"));
    }

    /// <summary>In a packet each close-up says which photo it is from, and the count comes last.</summary>
    [Test]
    public async Task InAPacket_OnlyTheAgreedWordsDiffer()
    {
        var ask = await AskPacketAsync(CloseUps(photo: 2));

        var shown = ask.Shown();
        Assert.That(shown, Has.Some.EqualTo($"Close-up 1, from photo 2.{Guess}"));
        Assert.That(shown[^1], Does.StartWith($"{Packet}\n\n"));
        Assert.That(shown[^1], Does.EndWith("people is the most people in any one photo."));
        Assert.That(FieldsOf(ask),
            Is.EqualTo(new[] { "closeups", "what", "steps", "now", "seen", "people" }));
    }

    /// <summary>With no close-up, whether anybody is there is asked instead.</summary>
    [Test]
    public async Task WithoutACloseUp_SomebodyIsAsked()
    {
        var look = await AskLookAsync([]);
        var packet = await AskPacketAsync([]);

        Assert.That(FieldsOf(look)[^1], Is.EqualTo("somebody"));
        Assert.That(FieldsOf(packet), Is.EqualTo(new[] { "steps", "now", "seen", "somebody", "people" }));
        Assert.That(TextOf(look) + TextOf(packet), Does.Not.Contain("closeups").And.Not.Contain("detector"));
    }

    /// <summary>A model on this computer never sees the form, so each word it may choose stands in the text.</summary>
    [Test]
    public async Task EveryAllowedWord_StandsInTheText()
    {
        var with = TextOf(await AskPacketAsync(CloseUps(photo: 2)));
        var without = TextOf(await AskPacketAsync([]));

        Assert.Multiple(() =>
        {
            foreach (var word in Enum.GetValues<CloseUpSeen>()) Assert.That(with, Does.Contain($"\"{word.Wire()}\""));
            foreach (var word in Enum.GetValues<SomebodySeen>())
                Assert.That(without, Does.Contain($"\"{word.Wire()}\""));
            foreach (var word in Enum.GetValues<DoingKind>()) Assert.That(with, Does.Contain($"\"{word.Wire()}\""));
        });
    }

    /// <summary>No prompt asks where anybody is from, or how their skin looks, and each says so itself.</summary>
    [Test]
    public void NothingAsksForOrigin() => Assert.Multiple(() =>
    {
        foreach (var prompt in new Enum[]
                     { ReaderMessage.Instructions, StoryMessage.Rules, DoingMessage.Rules, MarkMessage.Places })
        {
            Assert.That(MessageText.Template(prompt), Does.Contain("Say nothing of origin.").And.Not.Contain("ethnic")
                .And.Not.Contain("race").And.Not.Contain("skin"), $"{prompt.GetType().Name}.{prompt}");
        }
    });

    /// <summary>Close-ups never shorten the time a look has, whichever of the two times is the longer.</summary>
    [TestCase(60, 30, 60)]
    [TestCase(20, 30, 30)]
    public async Task WithACloseUp_ALookHasTheLongerTime(int one, int several, int expected)
    {
        var limits = ReadingLimits.Default with
        {
            OnePicture = TimeSpan.FromSeconds(one),
            SeveralPictures = TimeSpan.FromSeconds(several)
        };
        var clock = new FakeTimeProvider();
        var read = ReadLookAsync(PretendModel.Silent(), CloseUps(photo: null), limits, clock);

        clock.Advance(TimeSpan.FromSeconds(expected - 0.1));
        await Task.Delay(50);
        var isStillRead = !read.IsCompleted;
        clock.Advance(TimeSpan.FromSeconds(0.1));

        Assert.That(isStillRead, Is.True);
        Assert.That(Assert.ThrowsAsync<ReadingFailedException>(() => read.WaitAsync(TimeSpan.FromSeconds(20)))!.Why,
            Is.EqualTo(ReadingFailure.TimedOut));
    }

    /// <summary>A list of another length than was sent is taken as it is, and an unknown word says nothing.</summary>
    [Test]
    public async Task TheAnswer_IsReadThoughItsListIsWrong()
    {
        var model = PretendModel.Saying(
            """{"closeups":["animal","robot","person"],"what":"a cat","people":0,"persons":[],"others":[]}""");

        var reading = await ReadLookAsync(model, CloseUps(photo: null));

        Assert.That(reading.Opinion.CloseUps, Does.Contain(CloseUpSeen.Animal).And.Contain(CloseUpSeen.Person));
        Assert.That((reading.Count, reading.Opinion.What), Is.EqualTo(((int?)0, "a cat")));
    }

    private static CloseUp[] CloseUps(long? photo) =>
        [new CloseUp(new PictureToRead(ReadingTry.Jpeg(7), null), "cat", 87, 14, 48, photo)];

    private static string TextOf(KeptAsk ask) => string.Join('\n', ask.Messages.Select(message => message.Text));

    private static IReadOnlyList<string> FieldsOf(KeptAsk ask) =>
    [
        .. ((ChatResponseFormatJson)ask.Options!.ResponseFormat!).Schema!.Value.GetProperty("properties")
            .EnumerateObject().Select(field => field.Name)
    ];

    private static async Task<KeptAsk> AskLookAsync(IReadOnlyList<CloseUp> closeUps)
    {
        var model = PretendModel.Saying("""{"people":0,"persons":[],"others":[]}""");
        await ReadLookAsync(model, closeUps);
        return model.Asks.Single();
    }

    private static Task<StoryReading> ReadLookAsync(PretendModel model, IReadOnlyList<CloseUp> closeUps,
        ReadingLimits? limits = null, TimeProvider? clock = null)
    {
        var picture = new StoryPicture(ReadingTry.Jpegs(1)[0], "14:00:00");
        var question = new StoryQuestion([picture], [], [], "") { CloseUps = closeUps };
        return new PictureReader(model, limits ?? ReadingLimits.Default, clock ?? TimeProvider.System)
            .ReadStoryAsync(question, StoryLimits.Default, CancellationToken.None);
    }

    private static async Task<KeptAsk> AskPacketAsync(IReadOnlyList<CloseUp> closeUps)
    {
        var model = PretendModel.Saying("""{"steps":[],"now":"sits","seen":"clear"}""");
        var question = Questions.About(2, DoingWay.Separate) with { CloseUps = closeUps };
        await new PictureReader(model, ReadingLimits.Default, TimeProvider.System)
            .ReadDoingAsync(question, Questions.Room, CancellationToken.None);
        return model.Asks.Single();
    }
}
