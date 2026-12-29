using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Marks.Telling;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Describing;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Tests.Movements;
using Nagwag.Packs.Watch.Tests.People;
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

    /// <summary>The same man, as the watch's own photo shows him.</summary>
    private const string HeIsSeen = "man coat black cap boots bag";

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

    /// <summary>
    /// What he wears and how he stands is on the copy under his name, as on the watch's own photo.
    /// </summary>
    [Test]
    public async Task HowSomebodyIs_StandsOnTheCopy()
    {
        var model = PretendModel.Saying(Read(AMan.Replace("\"left\"", "\"posture\":\"standing\",\"left\"")));

        await AskAsync(model, isDescribed: true);

        var (photo, copy) = _screen.Marked.Single();
        var limits = ReadingLimits.Default with { Places = new SeenLimits(2576, 4784) };
        var look = await new PictureReader(model, limits, _camera.Clock)
            .ReadLookAsync(photo.ToPictureToRead(), [], CancellationToken.None);
        var marks = LabelledMarks.Of(look.Marks!, ["man 1"], [new PlateWords("black coat", "standing")]);
        // Without him both copies would be the same whatever stands under his name.
        Assert.That(marks.People, Is.EqualTo(1));
        Assert.That(copy.Span.SequenceEqual(PhotoMarker.Draw(new OfferedPhoto(photo, marks))), Is.True);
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
    /// Somebody the watch gave a number has that number on a photo they ask for. Only the words about earlier people go
    /// along with it, never an earlier photo.
    /// </summary>
    [Test]
    public async Task WhomTheWatchNamed_KeepsTheirNumber([Values] bool isDescribed)
    {
        _people.NoteTold(Descriptions.Show(_people, $"{HeIsSeen} ?").Single());
        var model = PretendModel.Saying(Read(Matched("on_the_list", like: "1")));

        var told = await AskAsync(model, isDescribed);

        var ask = model.Asks.Single();
        var pictures = ask.Messages.SelectMany(message => message.Contents).OfType<DataContent>();
        Assert.Multiple(() =>
        {
            Assert.That(told, Does.Contain("left to right: man 1, who looks like man 1 of before, "));
            Assert.That(ask.Words(), Does.Contain("People of earlier pictures").And.Contain("1: man"));
            Assert.That(pictures.Count(), Is.EqualTo(1));
            Assert.That(_people.HasGiven(PersonWord.Man, 2), Is.False);
        });
    }

    /// <summary>
    /// The first person of a chat is man 1, also when a photo they asked for is the first to show him. He is new once,
    /// and the watch then knows him by that number, which it has yet to tell them of.
    /// </summary>
    [Test]
    public async Task TheFirstPerson_IsMan1_EverywhereAfter()
    {
        var first = await AskAsync(PretendModel.Saying(Read(AMan)), isDescribed: true);
        var second = await AskAsync(PretendModel.Saying(Read(Matched("on_the_list", like: "1"))), isDescribed: false);
        var watched = Descriptions.Show(_people, $"{HeIsSeen} 1").Single();

        Assert.That(first, Does.Contain("man 1, new, "));
        Assert.That(second, Does.Contain("man 1, who looks like man 1 of before, "));
        Assert.That((watched.Number, watched.IsStillHere), Is.EqualTo((1, false)));
    }

    /// <summary>
    /// Somebody who may be man 1 or not has no number on their photo and uses none up. The watch's next photo says who
    /// he is, and that holds on the next photo they ask for. The AI isn't told that the program tells them, since for a
    /// photo of their own it doesn't.
    /// </summary>
    [TestCase("1", "man 1")]
    [TestCase("else", "man 2")]
    public async Task InDoubt_TheWatchsNextPhoto_Decides(string watched, string name)
    {
        _people.NoteTold(Descriptions.Show(_people, $"{HeIsSeen} ?").Single());

        var unsure = await AskAsync(PretendModel.Saying(Read(Matched("somebody_else"))), isDescribed: true);
        var gaveNone = !_people.HasGiven(PersonWord.Man, 2);
        var decided = Descriptions.Show(_people, $"{HeIsSeen} {watched}").Single();
        _people.NoteTold(decided);
        var after = await AskAsync(PretendModel.Saying(Read(Matched("on_the_list", name[^1..]))), isDescribed: true);

        Assert.Multiple(() =>
        {
            Assert.That(unsure, Does.Contain("a man with no number yet, who may be man 1 or somebody new"));
            Assert.That(unsure, Does.Contain("a man I can't place yet").And.Not.Contain("the program tells"));
            Assert.That((gaveNone, decided.TellName()), Is.EqualTo((true, name)));
            Assert.That(after, Does.Contain($"left to right: {name}, who looks like {name} of before, "));
        });
    }

    /// <summary>
    /// Their photo is read while the watch reads one of its own, both with the same list, so neither reader can know
    /// the other's new number. Whoever comes back last is held against the numbers there are by then: one new person
    /// never gets two, whichever of them is first.
    /// </summary>
    [Test]
    public async Task TwoPhotosReadAtOnce_GiveOnePersonOneNumber([Values] bool isKnown, [Values] bool isWatchFirst)
    {
        if (isKnown) Descriptions.Show(_people, $"{HeIsSeen} ?");
        var person = isKnown ? Matched("somebody_else") : AMan;
        var asked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var answer = new TaskCompletionSource<ChatResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        var model = new PretendModel(_ =>
        {
            asked.TrySetResult();
            return answer.Task;
        });

        var watchSent = _people.List();
        var asking = AskAsync(model, isDescribed: true);
        await asked.Task.WaitAsync(TimeSpan.FromSeconds(20));
        if (isWatchFirst) NameForTheWatch();
        answer.SetResult(await PretendModel.Saying(Read(person)).GetResponseAsync([]));
        await asking;
        if (!isWatchFirst) NameForTheWatch();

        // With man 1 there already, the two photos together make the stranger man 2, and nobody is man 3.
        var last = isKnown ? 2 : 1;
        Assert.That((_people.HasGiven(PersonWord.Man, last), _people.HasGiven(PersonWord.Man, last + 1)),
            Is.EqualTo((true, false)));

        void NameForTheWatch() => _people.Name(
            Descriptions.Look(Descriptions.Man() with { IsSomebodyElse = isKnown }), watchSent);
    }

    /// <summary>
    /// Man 1 is known, and a woman comes. The watch names her woman 2 while their own photo is still read with the
    /// list of before her. That reader says she isn't on it, which can't be said of woman 2, so she stays woman 2.
    /// </summary>
    [Test]
    public async Task WhomTheWatchNamedMeanwhile_IsntTakenForSomebodyElse()
    {
        const string her = "woman dress red none sandals nothing";
        const string read =
            """
            {"word":"woman","match":"somebody_else","like":null,"looks":{"clothing":"dress","colour":"red","hat":"none",
            "shoes":"sandals","carries":"nothing"},"left":125,"top":200,"right":375,"bottom":600}
            """;
        Descriptions.Show(_people, $"{HeIsSeen} ?");
        var model = new PretendModel(_ =>
        {
            Descriptions.Show(_people, $"{her} else");
            return PretendModel.Saying(Read(read)).GetResponseAsync([]);
        });

        var told = await AskAsync(model, isDescribed: true);

        Assert.That(told, Does.Contain("may be woman 2, or somebody else who looks like her"));
        Assert.That(_people.HasGiven(PersonWord.Woman, 3), Is.False);
    }

    /// <summary>The same man, with what the reader says of him and the list that went along.</summary>
    private static string Matched(string match, string like = "null") =>
        AMan.Replace("\"looks\"", $"\"match\":\"{match}\",\"like\":{like},\"looks\"", StringComparison.Ordinal);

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
