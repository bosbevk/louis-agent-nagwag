using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Describing;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Tests.Movements;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Photos.Describing;

/// <summary>
/// A photo the person asked for themselves: it opens at once as it was taken, is read once, and then its copy with the
/// marks of that very reading follows.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class MarkedViewTests
{
    /// <summary>Somebody in black, in the left half.</summary>
    private const string AMan =
        """
        {"word":"man","looks":{"clothing":"coat","colour":"black","hat":"cap","shoes":"boots","carries":"bag"},
        "left":125,"top":200,"right":375,"bottom":600}
        """;

    /// <summary>A place no mark can stand at.</summary>
    private const string Nowhere = "\"left\":null,\"top\":null,\"right\":null,\"bottom\":null";

    private readonly KeptScreen _screen = new() { TakesMarks = true };
    private readonly StagedCamera _camera = new() { Still = NightPhoto() };
    private readonly PeopleInThisChat _people = new(PeopleLimits.Default);

    /// <summary>
    /// It is open and bare while it is read. Then its marked copy opens, once, and the AI hears the name and the letter
    /// that stand on it. The reader is asked once, and gets the photo as it was taken.
    /// </summary>
    [Test]
    public async Task APhotoTheyAskedFor_OpensBare_AndThenMarked([Values] bool isDescribed)
    {
        (int Handed, int Marked) before = default;
        var model = new PretendModel(_ =>
        {
            before = (_screen.Handed.Count, _screen.Marked.Count);
            return PretendModel.Saying(Read(AMan)).GetResponseAsync([]);
        });

        var told = await AskAsync(model, isDescribed);

        var sent = model.Asks.Single().Messages.SelectMany(message => message.Contents).OfType<DataContent>();
        Assert.Multiple(() =>
        {
            Assert.That(before, Is.EqualTo((1, 0)));
            Assert.That((_screen.Handed.Count, _screen.Marked.Count), Is.EqualTo((1, 1)));
            Assert.That(sent.Single().Data.ToArray(), Is.EqualTo(NightPhoto()));
            Assert.That(told, Does.Contain("\nA: cat, it is new\n").And.Contain("letter in brackets"));
            Assert.That(told, Does.Contain("left to right: man 1, "));
            Assert.That(_screen.Followed, Is.EqualTo(new[] { new OpenedPhoto(ShownPhoto.Shown, IsMarked: true) }));
        });
    }

    /// <summary>The cat has no place, so that is said once, and the AI is given no letter for it.</summary>
    [Test]
    public async Task WhatHasNoPlace_IsSaidOnce()
    {
        var told = await AskAsync(PretendModel.Saying(Read(AMan, Nowhere)), isDescribed: true);

        Assert.That(_screen.Followed.Single().Unmarked, Is.EqualTo("the cat"));
        Assert.That(told, Does.Not.Contain("in brackets"));
    }

    /// <summary>
    /// With a model that gives no places the photo stays as it opened, the request is the one it always got, and
    /// nothing is said of marks.
    /// </summary>
    [Test]
    public async Task WithNoPlaces_ThePhotoStaysBare([Values] bool isDescribed)
    {
        var model = PretendModel.Saying(
            """
            {"seen":[{"what":"A yard.","pictures":[1]}],"cannot_tell":[],"people":"one","writing_to_you":false}
            """);

        await AskAsync(model, isDescribed, givesPlaces: false);

        Assert.That((_screen.Handed.Count, _screen.Marked.Count, _screen.Followed.Count), Is.EqualTo((1, 0, 0)));
        Assert.That(model.Asks.Single().Words(), Does.Not.Contain("persons:"));
    }

    /// <summary>Marks the screen can't take cost the marks alone, and the AI is given no letter.</summary>
    [Test]
    public async Task MarksThatCantBeShown_PointNowhere()
    {
        _screen.TakesMarks = false;

        var told = await AskAsync(PretendModel.Saying(Read(AMan)), isDescribed: true);

        Assert.That(told, Does.Contain("\ncat, it is new\n").And.Not.Contain("in brackets"));
        Assert.That(_screen.Followed.Single().Unmarked, Is.EqualTo("everybody and the cat"));
    }

    /// <summary>
    /// Nothing of earlier people is sent along. Whoever is on it gets a number nobody has, and the watchman's own list
    /// and names stay as they were.
    /// </summary>
    [Test]
    public async Task EarlierPeople_AreNeverSent_AndNoNumberIsGivenTwice()
    {
        var model = PretendModel.Saying(Read(AMan));

        await AskAsync(model, isDescribed: true);
        var second = await AskAsync(model, isDescribed: false);

        Assert.That(second, Does.Contain("man 2, ").And.Contain("Those names are for this photo alone"));
        Assert.That(model.Asks.Select(ask => ask.Words()), Is.All.Not.Contain("earlier"));
        Assert.That((_people.List().Count, _people.HasGiven(PersonWord.Man, 1)), Is.EqualTo((0, false)));
    }

    /// <summary>What the AI hears of a photo asked for through one of the two tools.</summary>
    private Task<string> AskAsync(PretendModel model, bool isDescribed, bool givesPlaces = true)
    {
        var limits = ReadingLimits.Default with { Places = givesPlaces ? new SeenLimits(2576, 4784) : null };
        var reader = new PictureReader(model, limits, _camera.Clock);
        var photographer = new EyePhotographer(_camera.OpenAsync, PhotoLimits.Default, _camera.Clock);
        var asked = isDescribed
            ? new ViewTools(photographer, _screen, reader, () => true, _people).DescribeView(CancellationToken.None)
            : new PhotoTools(photographer, _screen, new PhotoReading(reader, _screen, () => true, _people))
                .ShowPhoto(CancellationToken.None);
        return asked.WaitAsync(TimeSpan.FromSeconds(20));
    }

    /// <summary>What the reader answers: a yard with this person and a cat in it, at this place.</summary>
    private static string Read(string person, string at = "\"left\":500,\"top\":400,\"right\":600,\"bottom\":500") =>
        $$"""
        {"seen":[{"what":"A cat sits in a yard.","pictures":[1]}],"cannot_tell":[],"people":"one",
        "writing_to_you":false,"persons":[{{person}}],
        "marks":[{"kind":"animal","name":"cat","why":"it is new",{{at}}}]}
        """;

    /// <summary>A real picture of a night.</summary>
    private static byte[] NightPhoto() => File.ReadAllBytes(
        RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));
}
