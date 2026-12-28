using Microsoft.Extensions.AI;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.Reading.People.Places;

/// <summary>
/// The places a model gives beside a reading: what they are read as, and that nothing wrong with them ever costs the
/// reading or a name.
/// </summary>
public sealed class PlacedReadingTests
{
    private const string Looks =
        """{"clothing":"coat","colour":"black","hat":"cap","shoes":"boots","carries":"bag"}""";

    /// <summary>A man in the left half of the picture.</summary>
    private const string AMan = $$"""
        {"word":"man","looks":{{Looks}},"left":125,"top":250,"right":375,"bottom":750}
        """;

    /// <summary>Something small beside him.</summary>
    private const string AThing = """
        {"kind":"thing","name":"small dark shape","why":"it lies by the gate","left":500,"top":750,"right":625,
        "bottom":875}
        """;

    private static readonly SeenLimits Pixels = new(2576, 4784);

    /// <summary>People and things each get their place in shares of the photo, people first.</summary>
    [Test]
    public async Task APersonAndAThing_GetTheirPlaces()
    {
        var look = await ReadAsync(Answer($"[{AMan}]", $"[{AThing}]"));

        Assert.That(look.Marks?.Marks, Is.EqualTo(new PhotoMark[]
        {
            new(new ViewArea(0.125, 0.25, 0.25, 0.5), MarkKind.Man, "", "to see what they are doing", 0),
            new(new ViewArea(0.5, 0.75, 0.125, 0.125), MarkKind.Thing, "small dark shape", "it lies by the gate", null)
        }));
        Assert.That((look.Persons.Count, look.Reading.People), Is.EqualTo((1, PeopleSeen.One)));
    }

    /// <summary>
    /// Whatever is wrong with a person's place costs that mark alone: the person is still listed, and what is right
    /// still has its mark.
    /// </summary>
    [TestCase("\"left\":null,\"top\":null,\"right\":null,\"bottom\":null")]
    [TestCase("\"left\":\"100\",\"top\":200,\"right\":300,\"bottom\":700")]
    [TestCase("\"left\":100.5,\"top\":200,\"right\":300,\"bottom\":700")]
    [TestCase("\"left\":99999999999,\"top\":200,\"right\":300,\"bottom\":700")]
    [TestCase("\"left\":300,\"top\":200,\"right\":100,\"bottom\":700")]
    [TestCase("\"left\":100,\"top\":200,\"right\":300")]
    [TestCase("\"left\":{\"x\":[1]},\"top\":200,\"right\":300,\"bottom\":700")]
    public async Task AWrongPlace_CostsThatMarkAlone(string place)
    {
        var look = await ReadAsync(Answer($$"""[{"word":"man","looks":{{Looks}},{{place}}}]""", $"[{AThing}]"));

        Assert.That((look.Persons.Count, look.Marks?.Marks.Single().Name, look.Marks?.LeftOut),
            Is.EqualTo((1, "small dark shape", (int?)1)));
    }

    /// <summary>A wrong mark is left out by itself, and the right one beside it stays.</summary>
    [TestCase("null")]
    [TestCase("\"a dog\"")]
    [TestCase("{}")]
    [TestCase("""{"kind":7,"name":["x"],"why":null,"left":1,"top":1,"right":90,"bottom":90}""")]
    [TestCase("""{"kind":"man","name":"Piet","why":"","left":1,"top":1,"right":90,"bottom":90}""")]
    [TestCase("""{"kind":"thing","name":"\ud800","why":"","left":1,"top":1,"right":90,"bottom":90}""")]
    public async Task AWrongMark_CostsItselfAlone(string wrong)
    {
        var look = await ReadAsync(Answer($"[{AMan}]", $"[{wrong},{AThing}]"));

        Assert.That((look.Persons.Count, look.Marks?.Marks.Count, look.Marks?.LeftOut),
            Is.EqualTo((1, (int?)2, (int?)1)));
    }

    /// <summary>A list of marks that can't be read, or isn't there, costs the marks alone.</summary>
    [TestCase(null)]
    [TestCase("null")]
    [TestCase("{}")]
    [TestCase("\"none\"")]
    [TestCase("[")]
    public async Task AnUnreadableListOfMarks_CostsTheMarksAlone(string? marks)
    {
        var look = await ReadAsync(Answer($"[{AMan}]", marks));

        Assert.That((look.Persons.Count, look.Marks?.Marks.Single().Kind), Is.EqualTo((1, (MarkKind?)MarkKind.Man)));
    }

    /// <summary>A list of people that can't be read costs the names and their marks, and never the reading.</summary>
    [TestCase("[7]")]
    [TestCase("null")]
    [TestCase($$"""[{{AMan}},{"word":"robot"}]""")]
    public async Task AnUnreadableListOfPeople_LeavesTheReading(string persons)
    {
        var look = await ReadAsync(Answer(persons, $"[{AThing}]"));

        Assert.That((look.Persons.Count, look.Reading.People, look.Marks?.Marks.Single().Kind),
            Is.EqualTo((0, PeopleSeen.One, (MarkKind?)MarkKind.Thing)));
    }

    /// <summary>
    /// An answer that broke off loses the marks first, the names next and never the reading, whether or not the model
    /// says that it ran out of room.
    /// </summary>
    [Test, Combinatorial]
    public async Task AnAnswerCutShort_LosesTheMarksFirst(
        [Values("\"marks\":[{\"kind", "\"marks\":[", "\"looks\"", "\"persons\":[")] string upTo,
        [Values("length", "stop")] string because)
    {
        var whole = Answer($"[{AMan}]", $"[{AThing}]");
        var cut = whole[..(whole.IndexOf(upTo, StringComparison.Ordinal) + upTo.Length)];

        var look = await ReadAsync(cut, because);

        var left = upTo.StartsWith("\"marks\"", StringComparison.Ordinal) ? 1 : 0;
        Assert.That((look.Persons.Count, look.Marks?.Marks.Count, look.Reading.Seen.Single().What),
            Is.EqualTo((left, (int?)left, "A man stands at the gate.")));
    }

    /// <summary>One that broke off in the reading is none, as it always was.</summary>
    [Test]
    public void AnAnswerCutInTheReading_StaysNone()
    {
        var failed = Assert.ThrowsAsync<ReadingFailedException>(() =>
            ReadAsync("""{"seen":[{"what":"A man.","pictures":[1]}],"cannot""", "length"));

        Assert.That(failed!.Why, Is.EqualTo(ReadingFailure.CutShort));
    }

    /// <summary>
    /// A strip under the photo takes no share of it, and a place that reaches into it is none. One that can't be
    /// believed counts as no strip.
    /// </summary>
    [TestCase(60, 940, 0.5, 1)]
    [TestCase(200, 800, 0.47, 2)]
    [TestCase(0, 0, 0.47, 2)]
    public async Task TheStrip_IsNoPartOfThePhoto(int stripRows, int photoRows, double top, int marks)
    {
        const string low = """
            {"kind":"animal","name":"cat","why":"it sits low","left":10,"top":900,"right":90,"bottom":990}
            """;
        const string half = """
            {"kind":"animal","name":"dog","why":"it stands there","left":100,"top":470,"right":300,"bottom":700}
            """;
        var strip = stripRows == 0 ? null : new StripReply(StripOutcome.PutOn, stripRows, photoRows);

        var look = await ReadAsync(Answer("[]", $"[{half},{low}]"), strip: strip);

        Assert.That((look.Marks?.Marks.Count, look.Marks?.Marks[0].Area.Top),
            Is.EqualTo(((int?)marks, (double?)top)));
    }

    /// <summary>
    /// A model that gives no places, and a photo whose size can't be read, have the request and the reading of before.
    /// </summary>
    [Test]
    public async Task WithoutPlaces_NothingIsAskedOfThem([Values] bool canGiveThem)
    {
        var (jpeg, limits) = canGiveThem ? (ReadingTry.Jpeg(1), Pixels) : (ReadingTry.Sized(1000, 1000), null);
        var model = PretendModel.Saying(Answer($$"""[{"word":"man","looks":{{Looks}}}]""", null));

        var look = await ReadAsync(model, jpeg, limits);
        var ask = model.Asks.Single();

        Assert.Multiple(() =>
        {
            Assert.That((look.Persons.Count, look.Marks), Is.EqualTo((1, (PhotoMarks?)null)));
            Assert.That(ask.Words(), Does.Not.Contain("marks").And.Not.Contain("pixels"));
            Assert.That(ask.Options!.MaxOutputTokens, Is.EqualTo(5000));
        });
    }

    /// <summary>
    /// The marks have tokens and time of their own on top of the list's, and never ask for more than a person may set.
    /// </summary>
    [TestCase(4000, 6000)]
    [TestCase(6500, 8000)]
    public async Task TheMarks_HaveRoomAndTimeOfTheirOwn(int set, int asked)
    {
        var limits = ReadingLimits.Default with { AnswerTokens = set, Places = Pixels };
        var picture = new PictureToRead(ReadingTry.Sized(1000, 1000), null);
        var model = PretendModel.Saying(Answer("[]", "[]"));
        await new PictureReader(model, limits, TimeProvider.System)
            .ReadLookAsync(picture, [], CancellationToken.None);
        var clock = new FakeTimeProvider();
        var read = new PictureReader(PretendModel.Silent(), limits, clock)
            .ReadLookAsync(picture, [], CancellationToken.None);
        clock.Advance(limits.OnePicture + TimeSpan.FromSeconds(9.9));
        var isStillRead = !read.IsCompleted;
        clock.Advance(TimeSpan.FromSeconds(0.1));

        Assert.That((model.Asks.Single().Options!.MaxOutputTokens, isStillRead), Is.EqualTo((asked, true)));
        Assert.That(Assert.ThrowsAsync<ReadingFailedException>(() => read.WaitAsync(TimeSpan.FromSeconds(20)))!.Why,
            Is.EqualTo(ReadingFailure.TimedOut));
    }

    /// <summary>A whole answer with these lists; no marks at all when there are none to say.</summary>
    private static string Answer(string persons, string? marks) =>
        $$"""
          {"seen":[{"what":"A man stands at the gate.","pictures":[1]}],"cannot_tell":[],"people":"one",
          "writing_to_you":false,"persons":{{persons}}{{(marks is null ? "" : $",\"marks\":{marks}")}}}
          """;

    /// <summary>Has this answer read, of a picture 1000 pixels wide and high.</summary>
    private static Task<LookReading> ReadAsync(string answer, string because = "stop", StripReply? strip = null) =>
        ReadAsync(PretendModel.Saying(answer, new ChatFinishReason(because)), ReadingTry.Sized(1000, 1000), Pixels,
            strip);

    /// <summary>Has this model read this picture.</summary>
    private static Task<LookReading> ReadAsync(PretendModel model, ReadOnlyMemory<byte> jpeg, SeenLimits? places,
        StripReply? strip = null) =>
        new PictureReader(model, ReadingLimits.Default with { Places = places }, TimeProvider.System)
            .ReadLookAsync(new PictureToRead(jpeg, strip), [], CancellationToken.None);
}
