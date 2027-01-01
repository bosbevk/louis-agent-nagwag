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
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.Story.Counting;
using Nagwag.Packs.Watch.Tests.Reading.Doing;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Reading.CloseUps;

/// <summary>What goes out when close-ups go along. The words were measured, so each letter is held.</summary>
public sealed class CloseUpRequestTests
{
    private const string Look =
        "A photo from a camera at a home, with close-ups of places in that same photo. The strip at the edge is the " +
        "camera's own writing. First judge every close-up by itself, then the whole photo. Answer with JSON: seen is " +
        "\"clear\", or \"too dark\" or \"too blurred\" when the photo hardly shows anything; closeups is a list with " +
        "one word for each close-up, in order: \"person\", \"animal\", \"thing\" or \"unclear\"; what is at most 12 " +
        "words on who or what is there; people is how many people are in the whole photo.";

    private const string LookAlone =
        "A photo from a camera at a home. The strip at the edge is the camera's own writing. Answer with JSON: seen " +
        "is \"clear\", or \"too dark\" or \"too blurred\" when the photo hardly shows anything; what is at most 12 " +
        "words on who or what is there; people is how many people are in the whole photo.";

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
        Assert.That(shown, Is.EqualTo(new[]
        {
            "The whole photo:", "image/jpeg FFD8FFE001FFD9", $"Close-up 1.{Guess}", "image/jpeg FFD8FFE007FFD9", Look
        }));
        Assert.That(FieldsOf(ask), Is.EqualTo(new[] { "seen", "closeups", "what", "people" }));
    }

    /// <summary>With no close-up it is the photo and one question, and nothing said of earlier photos.</summary>
    [Test]
    public async Task InALookWithoutACloseUp_OnlyThePhotoAndTheQuestionGoOut()
    {
        var ask = await AskLookAsync([]);

        Assert.That(ask.Shown(), Is.EqualTo(new[] { "image/jpeg FFD8FFE001FFD9", LookAlone }));
        Assert.That(ask.Messages, Has.Count.EqualTo(1), "no rules go along");
        Assert.That(FieldsOf(ask), Is.EqualTo(new[] { "seen", "what", "people" }));
    }

    /// <summary>In a packet each close-up says which photo it is from, and how people look comes last.</summary>
    [Test]
    public async Task InAPacket_OnlyTheAgreedWordsDiffer()
    {
        var ask = await AskPacketAsync(CloseUps(photo: 2));

        var shown = ask.Shown();
        Assert.That(shown, Has.Some.EqualTo($"Close-up 1, from photo 2.{Guess}"));
        Assert.That(shown[^1], Does.StartWith($"{Packet}\n\n"));
        Assert.That(shown[^1],
            Does.Contain("people is the most people in any one photo.\n\npersons: ").And.Contain("\nhair: "));
        Assert.That(shown[^1], Does.Contain("\nface: ").And.Contain("\nage: how old they look."));
        Assert.That(FieldsOf(ask),
            Is.EqualTo(new[] { "closeups", "what", "steps", "now", "seen", "people", "persons" }));
    }

    /// <summary>With no close-up, whether anybody is there is asked instead.</summary>
    [Test]
    public async Task WithoutACloseUp_SomebodyIsAsked()
    {
        var packet = await AskPacketAsync([]);

        Assert.That(FieldsOf(packet), Is.EqualTo(new[] { "steps", "now", "seen", "somebody", "people", "persons" }));
        Assert.That(TextOf(packet), Does.Not.Contain("closeups").And.Not.Contain("detector"));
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
            foreach (var word in Enum.GetValues<HairKind>()) Assert.That(with, Does.Contain($"\"{word.Wire()}\""));
            foreach (var word in Enum.GetValues<AgeKind>()) Assert.That(with, Does.Contain($"\"{word.Wire()}\""));
            foreach (var word in Enum.GetValues<FaceKind>()) Assert.That(with, Does.Contain(word.Wire()));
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
            """{"seen":"clear","closeups":["animal","robot","person"],"what":"a cat","people":0}""");

        var reading = await ReadLookAsync(model, CloseUps(photo: null));

        Assert.That(reading.CloseUps, Is.EqualTo(new[]
            { CloseUpSeen.Animal, CloseUpSeen.Unclear, CloseUpSeen.Person }));
        Assert.That((reading.Count, reading.What), Is.EqualTo(((int?)0, "a cat")));
    }

    /// <summary>A photo that hardly shows anything never says that nobody is there, but a count there stands.</summary>
    [TestCase("too dark", 0, null)]
    [TestCase("too blurred", 0, null)]
    [TestCase("too dark", 1, 1)]
    [TestCase("clear", 0, 0)]
    public async Task ADarkPhoto_IsNeverNobody(string seen, int people, int? expected)
    {
        var model = PretendModel.Saying($$"""{"seen":"{{seen}}","what":"a street","people":{{people}}}""");

        var reading = await ReadLookAsync(model, []);

        Assert.That(reading.Count, Is.EqualTo(expected));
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
        var model = PretendModel.Saying("""{"seen":"clear","what":"a street","people":0}""");
        await ReadLookAsync(model, closeUps);
        return model.Asks.Single();
    }

    private static Task<CountReading> ReadLookAsync(PretendModel model, IReadOnlyList<CloseUp> closeUps,
        ReadingLimits? limits = null, TimeProvider? clock = null) =>
        new PictureReader(model, limits ?? ReadingLimits.Default, clock ?? TimeProvider.System)
            .ReadCountAsync(ReadingTry.Jpegs(1)[0], closeUps, isSmaller: false, ReasoningEffort.None,
                CancellationToken.None);

    private static async Task<KeptAsk> AskPacketAsync(IReadOnlyList<CloseUp> closeUps)
    {
        var model = PretendModel.Saying("""{"steps":[],"now":"sits","seen":"clear"}""");
        var question = Questions.About(2, DoingWay.Separate) with { CloseUps = closeUps };
        await new PictureReader(model, ReadingLimits.Default, TimeProvider.System)
            .ReadDoingAsync(question, Questions.Room, CancellationToken.None);
        return model.Asks.Single();
    }
}
