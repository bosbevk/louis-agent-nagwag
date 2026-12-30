using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Pictures.Opening;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Reading.First;

/// <summary>
/// The boxes a model gives at first sight, on the small copy without the strip: where they land on the whole photo, and
/// that nothing wrong with them ever changes what was seen.
/// </summary>
public sealed class FirstBoxTests
{
    private const int Side = 512;
    private const int StripRows = 60;

    /// <summary>A box in thousandths, over the second quarter across and the third down.</summary>
    private const string ABox = """{"left":250,"top":500,"right":500,"bottom":750}""";

    private const string AnotherBox = """{"left":600,"top":500,"right":800,"bottom":750}""";

    private static readonly FirstSight TwoMen = new(2, FirstWho.Man, FirstPlace.Left, Sure: true);

    /// <summary>A real picture, since a smaller copy of it is made.</summary>
    private static readonly byte[] Photo = File.ReadAllBytes(
        RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));

    /// <summary>
    /// A box is counted on the small copy in the model's own way, and lands on the same place of the whole photo above
    /// its strip, labelled by what the person is.
    /// </summary>
    [Test]
    public async Task ABox_LandsOnTheWholePhoto([Values] bool inPixels)
    {
        var size = PictureSize.TryRead(Photo)!;
        var down = (double)Side * (size.Height - StripRows) / size.Width;
        var box = inPixels
            ? $$"""{"left":128,"top":{{Math.Round(down / 2)}},"right":256,"bottom":{{Math.Round(down * 3 / 4)}}}"""
            : ABox;
        IPlaceWay way = inPixels ? new SeenLimits(2576, 4784) : new Thousandths();

        var (sight, ask) = await ReadAsync(Answer($"[{box}]"), way);

        var mark = sight.Boxes!.All.Single();
        Assert.Multiple(() =>
        {
            Assert.That(mark.Label, Is.EqualTo("man"));
            Assert.That(mark.Mark.Area.Left, Is.EqualTo(0.25).Within(0.005));
            Assert.That(mark.Mark.Area.Top, Is.EqualTo(0.5).Within(0.005));
            Assert.That(mark.Mark.Area.Width, Is.EqualTo(0.25).Within(0.005));
            Assert.That(mark.Mark.Area.Height, Is.EqualTo(0.25).Within(0.005));
            Assert.That(ask.Words(), Does.Contain(inPixels ? $"which is {Side} wide" : "thousandths"));
        });
    }

    /// <summary>
    /// A wrong box costs itself alone, also when the answer breaks off in it, and whoever is there is told as ever.
    /// </summary>
    [TestCase($",\"boxes\":[null,{ABox}]", 1)]
    [TestCase($$""","boxes":[{"left":900,"top":1,"right":100,"bottom":90},{{ABox}}]""", 1)]
    [TestCase(""","boxes":[{"left":0,"top":0,"right":1000,"bottom":1000}]""", 0)]
    [TestCase($",\"boxes\":[{ABox},{AnotherBox},{AnotherBox}]", 2)]
    [TestCase($$""","boxes":[{"kind":"dog","left":1,"top":1,"right":90,"bottom":90},{{ABox}}]""", 1)]
    [TestCase(""","boxes":[{"kind":"cannot_tell","left":1,"top":1,"right":90,"bottom":90}]""", 1)]
    [TestCase(",\"boxes\":7", 0)]
    [TestCase("", 0)]
    [TestCase(",\"boxes\":[{\"left\":25", 0, "length")]
    public async Task AWrongBox_CostsItselfAlone(string boxes, int kept, string because = "stop")
    {
        var end = because == "length" ? "" : "}";
        var answer = $$"""{"count":2,"who":"man","where":"left","sure":true{{boxes}}{{end}}""";

        var (sight, _) = await ReadAsync(answer, new Thousandths(), because);

        Assert.That(sight with { Boxes = null }, Is.EqualTo(TwoMen));
        Assert.That(sight.Boxes?.People ?? 0, Is.EqualTo(kept));
    }

    /// <summary>
    /// The first look is told that an animal is nobody and that somebody who crawls is, and says of each box what is in
    /// it before where that is.
    /// </summary>
    [Test]
    public async Task WhetherItIsAnAnimal_IsAskedFirst()
    {
        var (_, ask) = await ReadAsync(Answer($"[{ABox}]"), new Thousandths());

        var words = ask.Words().ReplaceLineEndings(" ");
        var form = ((ChatResponseFormatJson)ask.Options!.ResponseFormat!).Schema!.Value.GetRawText();
        Assert.Multiple(() =>
        {
            Assert.That(words, Does.Contain("An animal is no person, even one that somebody holds upright. Somebody " +
                                            "bent over or crawling is a person: count them when in doubt."));
            Assert.That(words, Does.Contain("kind first: person, cat, dog, other_animal, or cannot_tell when it may " +
                                            "be either."));
            // With the colon each is a part of the form, since "left" is a word for where somebody is too.
            Assert.That(form.IndexOf("\"kind\":", StringComparison.Ordinal),
                Is.InRange(0, form.IndexOf("\"left\":", StringComparison.Ordinal)));
        });
    }

    /// <summary>A model that gives no places is asked for no box, in no word.</summary>
    [Test]
    public async Task WithoutPlaces_NoBoxIsAskedFor()
    {
        var (sight, ask) = await ReadAsync("""{"count":2,"who":"man","where":"left","sure":true}""", null);

        var form = ((ChatResponseFormatJson)ask.Options!.ResponseFormat!).Schema!.Value.GetRawText();
        Assert.That(sight, Is.EqualTo(TwoMen));
        Assert.That(ask.Words() + form, Does.Not.Contain("box"));
    }

    /// <summary>One man at first sight, with these boxes.</summary>
    private static string Answer(string boxes) =>
        $$"""{"count":1,"who":"man","where":"left","sure":true,"boxes":{{boxes}}}""";

    /// <summary>Has this answer read of the photo with a strip under it, and gives what was asked too.</summary>
    private static async Task<(FirstSight Sight, KeptAsk Ask)> ReadAsync(string answer, IPlaceWay? places,
        string because = "stop")
    {
        var model = PretendModel.Saying(answer, new ChatFinishReason(because));
        var limits = ReadingLimits.Default with { FirstSide = Side, Places = places };
        var rows = PictureSize.TryRead(Photo)!.Height - StripRows;
        var picture = new PictureToRead(Photo, new StripReply(StripOutcome.PutOn, StripRows, rows));

        var sight = await new PictureReader(model, limits, TimeProvider.System)
            .ReadFirstAsync(picture, ReasoningEffort.None, CancellationToken.None);
        return (sight, model.Asks.Single());
    }
}
