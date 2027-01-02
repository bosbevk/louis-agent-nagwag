using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Reading.Doing;

/// <summary>What goes to a model that is asked what is done: our words, the small photos and the newest one.</summary>
public sealed class DoingRequestTests
{
    private const string Nothing = """{"steps":[],"now":"sits","seen":"clear"}""";

    /// <summary>The collage comes after the photos' numbers and times, and the newest photo whole after it.</summary>
    [Test]
    public async Task TheNewestWholePhoto_ComesLast_AfterTheCollage()
    {
        var ask = await SendAsync(Questions.About(2));

        Assert.That(ask.Shown(), Is.EqualTo(new[]
        {
            "The small photos, all in the next picture:\nPhoto 1, 14:00:01\nPhoto 2, 14:00:02, the whole photo",
            "image/jpeg FFD8FFE001FFD9",
            "The newest photo, whole:",
            "image/jpeg FFD8FFE009FFD9",
            "Fill in the form about the small photos."
        }));
    }

    /// <summary>Sent one by one, each picture follows its own number and time, and no other comes after them.</summary>
    [Test]
    public async Task OneByOne_EachPictureFollowsItsNumberAndTime()
    {
        var ask = await SendAsync(Questions.About(2, DoingWay.Separate));

        Assert.That(ask.Shown(), Is.EqualTo(new[]
        {
            "Photo 1, 14:00:01", "image/jpeg FFD8FFE001FFD9",
            "Photo 2, 14:00:02, the whole photo", "image/jpeg FFD8FFE002FFD9",
            "Fill in the form about the small photos."
        }));
    }

    /// <summary>
    /// A film strip is one picture, and the words before it say how many photos it really shows, which is the newest
    /// and that they are half a second apart only where they are.
    /// </summary>
    [TestCase(true, "half a second apart")]
    [TestCase(false, "a moment apart")]
    public async Task AFilmStrip_IsOnePicture_ToldAsWhatItIs(bool isEven, string apart)
    {
        var ask = await SendAsync(Questions.About(5, DoingWay.FilmStrip) with { IsEveryHalfSecond = isEven });

        Assert.That(ask.Messages[0].Text.Split("\n\n")[0].ReplaceLineEndings(" "), Is.EqualTo(
            $"""
            You get one picture: a film strip, the timeline of 5 photos of the same place, {apart}, each with its
            number, date and time above it. Photo 1 is the oldest and photo 5 the newest.
            """.ReplaceLineEndings(" ")));
        Assert.That(ask.Shown(), Is.EqualTo(new[]
        {
            "The timeline", "image/jpeg FFD8FFE001FFD9", "Fill in the form about the small photos."
        }));
    }

    /// <summary>The ways ask the same, but for the paragraph that says what is sent.</summary>
    [TestCase(DoingWay.Separate)]
    [TestCase(DoingWay.FilmStrip)]
    public async Task TheWays_DifferOnlyInWhatIsSaidToBeSent(DoingWay way)
    {
        var collage = (await SendAsync(Questions.About(2))).Messages[0].Text.Split("\n\n");
        var other = (await SendAsync(Questions.About(2, way))).Messages[0].Text.Split("\n\n");

        Assert.That(other[0], Is.Not.EqualTo(collage[0]));
        Assert.That(other.Skip(1), Is.EqualTo(collage.Skip(1)));
        Assert.That(collage, Has.Some.StartsWith("steps: at most 3 things"));
    }

    /// <summary>
    /// The model can do nothing but answer: it has no tools, gets our words and these pictures, thinks none, and may
    /// say no more than it was given room for.
    /// </summary>
    [Test]
    public async Task TheRequest_HasNoTools_AndNothingElse()
    {
        var ask = await SendAsync(Questions.About(2));

        Assert.That(ask.Options!.Tools, Is.Null);
        Assert.That(ask.Messages.Select(message => message.Role),
            Is.EqualTo(new[] { ChatRole.System, ChatRole.User }));
        Assert.That(ask.Options.Reasoning!.Effort, Is.EqualTo(ReasoningEffort.None));
        Assert.That(ask.Options.MaxOutputTokens, Is.EqualTo(Questions.Room.AnswerTokens));
    }

    /// <summary>The form offers the words a watchman needs, a bat swung and a thing thrown among them.</summary>
    [Test]
    public async Task TheForm_OffersItsFixedWords()
    {
        var ask = await SendAsync(Questions.About(2));

        var form = JsonSerializer.Serialize(((ChatResponseFormatJson)ask.Options!.ResponseFormat!).Schema);
        Assert.That(form, Does.Contain("\"swings\"").And.Contain("\"throws\"").And.Contain("\"sits_down\""));
        Assert.That(form, Does.Contain("\"only\"").And.Contain("\"animal\"").And.Contain("\"cannot_tell\""));
    }

    /// <summary>
    /// It lets a model write no more steps than it is asked for, and asks nothing of how people look, so a whole
    /// answer is always a short one.
    /// </summary>
    [TestCase(1)]
    [TestCase(3)]
    public async Task TheForm_HoldsNoMoreThanIsAskedFor(int steps)
    {
        var model = PretendModel.Saying(Nothing);
        await new PictureReader(model, ReadingLimits.Default, TimeProvider.System).ReadDoingAsync(
            Questions.About(2), Questions.Room with { Steps = steps }, CancellationToken.None);

        var ask = model.Asks.Single();
        var fields = ((ChatResponseFormatJson)ask.Options!.ResponseFormat!).Schema!.Value.GetProperty("properties");
        Assert.That(fields.GetProperty("steps").GetProperty("maxItems").GetInt32(), Is.EqualTo(steps));
        Assert.That(fields.TryGetProperty("persons", out _), Is.False);
        Assert.That(ask.Messages[0].Text, Does.Not.Contain("hair"));
    }

    /// <summary>
    /// A collage or a film strip is one picture and one by one is one each; anything else is our own mistake.
    /// </summary>
    [TestCase(DoingWay.Collage, 2)]
    [TestCase(DoingWay.FilmStrip, 3)]
    [TestCase(DoingWay.Separate, 1)]
    public void PicturesThatDontFitTheWay_AreRefused_BeforeAnythingIsSent(DoingWay way, int pictures)
    {
        var model = PretendModel.Saying(Nothing);
        var question = Questions.About(3, way) with { Small = ReadingTry.Jpegs(pictures) };
        var reader = new PictureReader(model, ReadingLimits.Default, TimeProvider.System);

        Assert.That(
            () => reader.ReadDoingAsync(question, Questions.Room, CancellationToken.None), Throws.ArgumentException);
        Assert.That(model.Asks, Is.Empty);
    }

    private static async Task<KeptAsk> SendAsync(DoingQuestion question)
    {
        var model = PretendModel.Saying(Nothing);
        await new PictureReader(model, ReadingLimits.Default, TimeProvider.System)
            .ReadDoingAsync(question, Questions.Room, CancellationToken.None);
        return model.Asks.Single();
    }
}
