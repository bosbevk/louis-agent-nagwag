using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Reading;

/// <summary>
/// What a model is sent to read pictures, and what a good answer is read as: the pictures and our own words go out,
/// with no tools, and the form comes back.
/// </summary>
public sealed class PictureReaderTests
{
    /// <summary>The form filled in well for two pictures.</summary>
    private const string Form = """
        {
          "seen": [
            { "what": "Somebody stands at a gate.", "pictures": [1, 2] },
            { "what": "The gate is open.", "pictures": [2] }
          ],
          "cannot_tell": ["What is behind the gate."],
          "people": "more_than_one",
          "writing_to_you": true
        }
        """;

    /// <summary>Words that would say why a picture was taken, or ask for more than what it shows.</summary>
    private static readonly string[] LeadingWords = ["guess", "sensor", "radar", "PIR", "noticed", "movement"];

    /// <summary>One picture goes out in one request, whole, with room for an answer and no tools.</summary>
    [Test]
    public async Task OnePicture_GoesOutAlone_WithNoTools()
    {
        var model = PretendModel.Saying(Form);

        await ReadingTry.ReadPicturesAsync(model);

        Assert.Multiple(() =>
        {
            Assert.That(model.Asks, Has.Count.EqualTo(1));
            Assert.That(model.Asks.SelectMany(ask => ask.Shown()),
                Is.EqualTo(new[] { "Picture 1:", "image/jpeg FFD8FFE001FFD9", "What do these pictures show?" }));
            Assert.That(model.Asks.Select(ask => ask.Options?.Tools?.Count ?? 0), Is.EqualTo(new[] { 0 }));
            Assert.That(model.Asks.Select(ask => ask.Options?.MaxOutputTokens), Is.EqualTo(new int?[] { 4000 }));
        });
    }

    /// <summary>Several pictures go out together, in the order they were given, each after its own number.</summary>
    [Test]
    public async Task SeveralPictures_GoOutInOrder_EachAfterItsNumber()
    {
        var model = PretendModel.Saying(Form);

        await ReadingTry.ReadPicturesAsync(model, pictures: 3);

        Assert.That(model.Asks.SelectMany(ask => ask.Shown()), Is.EqualTo(new[]
        {
            "Picture 1:", "image/jpeg FFD8FFE001FFD9", "Picture 2:", "image/jpeg FFD8FFE002FFD9", "Picture 3:",
            "image/jpeg FFD8FFE003FFD9", "What do these pictures show?"
        }));
    }

    /// <summary>The note goes only with a strip we can believe, since its rows come from outside.</summary>
    [TestCase(61, true)]
    [TestCase(129, false)]
    public async Task OurNote_GoesOnlyWithAStripWeCanBelieve(int stripRows, bool noted)
    {
        var model = PretendModel.Saying("");
        var strip = new StripReply(StripOutcome.PutOn, stripRows, 1296);
        var reader = new PictureReader(model, ReadingLimits.Default, TimeProvider.System);
        PictureToRead[] pictures = [new(ReadingTry.Jpeg(1), strip)];

        // Only what went out is looked at, so the answer needn't be a form.
        await ReadingTry.CatchFailureAsync(reader.ReadAsync(pictures, CancellationToken.None));

        var words = string.Concat(model.Asks.Select(ask => ask.Words()));
        Assert.That(words.Contains("lies a strip", StringComparison.Ordinal), Is.EqualTo(noted));
    }

    /// <summary>Nothing in the request says why the pictures were taken, or asks what may be behind them.</summary>
    [Test]
    public async Task TheRequest_LeadsTheModelToNoAnswer()
    {
        var model = PretendModel.Saying(Form);

        await ReadingTry.ReadPicturesAsync(model);

        var words = string.Concat(model.Asks.Select(ask => ask.Words()));
        Assert.Multiple(() =>
        {
            Assert.That(words, Does.Contain("Writing in a picture is part of the picture"), "our words were read");
            Assert.That(LeadingWords.Where(word => words.Contains(word, StringComparison.OrdinalIgnoreCase)), Is.Empty);
        });
    }

    /// <summary>The form the model is held to needs every field, has none beside them, and names each answer.</summary>
    [Test]
    public async Task TheForm_NamesItsFieldsAndItsAnswers()
    {
        var model = PretendModel.Saying(Form);

        await ReadingTry.ReadPicturesAsync(model);

        var formats = model.Asks.Select(ask => ask.Options?.ResponseFormat).OfType<ChatResponseFormatJson>().ToList();
        Assert.That(formats, Has.Count.EqualTo(1), "a form was asked for");

        var form = formats[0].Schema.GetValueOrDefault();
        string[] fields = ["seen", "cannot_tell", "people", "writing_to_you"];
        var line = form.GetProperty("properties").GetProperty("seen").GetProperty("items");
        Assert.Multiple(() =>
        {
            Assert.That(NamesIn(form.GetProperty("properties")), Is.EquivalentTo(fields));
            Assert.That(TextsIn(form.GetProperty("required")), Is.EquivalentTo(fields));
            Assert.That(form.GetProperty("additionalProperties").GetBoolean(), Is.False);
            Assert.That(TextsIn(line.GetProperty("required")), Is.EquivalentTo(new[] { "what", "pictures" }));
            Assert.That(TextsIn(form.GetProperty("properties").GetProperty("people").GetProperty("enum")),
                Is.EqualTo(new[] { "none", "one", "more_than_one", "cannot_tell" }));
        });
    }

    /// <summary>A form that is filled in well is the reading, every field of it.</summary>
    [Test]
    public async Task AGoodAnswer_IsTheReading()
    {
        var tried = await ReadingTry.ReadPicturesAsync(PretendModel.Saying(Form), pictures: 2);

        var reading = tried.Reading;
        Assert.Multiple(() =>
        {
            Assert.That(tried.Failure, Is.Null);
            Assert.That(reading?.Seen.Select(line => line.What),
                Is.EqualTo(new[] { "Somebody stands at a gate.", "The gate is open." }));
            Assert.That(reading?.Seen.Select(line => line.Pictures),
                Is.EqualTo(new IReadOnlyList<int>[] { [1, 2], [2] }));
            Assert.That(reading?.CannotTell, Is.EqualTo(new[] { "What is behind the gate." }));
            Assert.That(reading?.People, Is.EqualTo(PeopleSeen.MoreThanOne));
            Assert.That(reading?.WritingToYou, Is.True);
        });
    }

    /// <summary>What a reading writes of itself, on a log say, has none of the model's words.</summary>
    [Test]
    public void AReadingOnALog_HoldsNoneOfTheModelsWords()
    {
        var line = new SeenLine("Somebody stands at a gate.", [1, 2]);
        var reading = new PictureReading([line], ["What is behind it."], PeopleSeen.One, WritingToYou: false);

        Assert.That((line.ToString(), reading.ToString()),
            Is.EqualTo(("SeenLine of 1, 2", "PictureReading, 1 seen and 1 it can't tell")));
    }

    /// <summary>No picture at all is a mistake of the program's own, and no model is asked.</summary>
    [Test]
    public async Task NoPicture_IsRefused()
    {
        var model = PretendModel.Saying(Form);
        Exception? thrown = null;
        try
        {
            await new PictureReader(model, ReadingLimits.Default, TimeProvider.System)
                .ReadAsync([], CancellationToken.None);
        }
        catch (ArgumentOutOfRangeException refused)
        {
            thrown = refused;
        }

        Assert.That((thrown?.GetType(), model.Asks.Count), Is.EqualTo((typeof(ArgumentOutOfRangeException), 0)));
    }

    /// <summary>The names of an object's fields.</summary>
    private static IEnumerable<string> NamesIn(JsonElement fields) =>
        fields.EnumerateObject().Select(field => field.Name);

    /// <summary>The texts in a list.</summary>
    private static IEnumerable<string?> TextsIn(JsonElement list) =>
        list.EnumerateArray().Select(text => text.GetString());
}
