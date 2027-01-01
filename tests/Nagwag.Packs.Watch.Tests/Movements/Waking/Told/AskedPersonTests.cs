using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Told.Asking;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Pictures.Opening;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Told;

/// <summary>
/// A small model writes all sorts of things for the number of a told photo. Whoever is meant is still looked at, and is
/// called by their clothes.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class AskedPersonTests
{
    private const string Hands = "What is in their hands?";

    private static readonly DateTimeOffset Evening = new(2026, 12, 24, 18, 17, 0, TimeSpan.Zero);

    private readonly PretendModel _model =
        PretendModel.Saying("""{"answer":"A torch.","can_tell":true,"sure":"sure"}""");

    private readonly PhotoOpener _opener;
    private readonly OfferedPhotos _photos;
    private readonly WatchNotes _notes;

    /// <summary>A chat whose waking has begun, with room for three photos.</summary>
    public AskedPersonTests()
    {
        var screen = new KeptScreen();
        _opener = new PhotoOpener(screen);
        _photos = new OfferedPhotos(WakeLimits.Default with { PhotosKept = 3 }, screen, _opener);
        _notes = new WatchNotes(TimeProvider.System) { Photos = _photos };
    }

    /// <summary>A figure alone is a number, and so is the only one among words. "Man 1" is a person's.</summary>
    [TestCase("2", 2, null, false)]
    [TestCase(" 2 ", 2, null, false)]
    [TestCase("1.0", 1, null, false)]
    [TestCase("-1", -1, null, false)]
    [TestCase("number 2, please", 2, null, true)]
    [TestCase("#2", 2, null, true)]
    [TestCase("man 1 (red jacket)", 0, 1, false)]
    [TestCase("Woman 12", 0, 12, false)]
    [TestCase("the man", 0, null, false)]
    [TestCase("1 or 2", 0, null, false)]
    [TestCase("13:37", 0, null, false)]
    [TestCase("99999999999", 0, null, false)]
    [TestCase("", 0, null, false)]
    [TestCase(null, 0, null, false)]
    public void WhatTheModelWrote_IsReadAsANumberOrAPerson(string? written, int number, int? person, bool isLoose)
    {
        Assert.That(AskedNumber.Read(written), Is.EqualTo(new AskedNumber(number, person, isLoose)));
    }

    /// <summary>Whatever stands there, the one person of the newest photo is cut out and looked at.</summary>
    [TestCase("man 1 (red jacket)")]
    [TestCase("man 7")]
    [TestCase("the man")]
    [TestCase("number 9")]
    [TestCase("")]
    public async Task WithOnePersonThere_TheirCloserLookIsMade(string number)
    {
        await TellAsync(Somebody("man 1", "red jacket", 0.1));

        var answer = await Tools().AskToldPhoto(Hands, number);

        Assert.That(IsCut(), Is.True);
        Assert.That(answer, Does.Contain("one person alone: the man in the red jacket.").And.Contain("A torch.")
            .And.Not.Contain("man 1").And.Not.Contain("Exception"));
    }

    /// <summary>A number among words still picks the photo of what was told under it.</summary>
    [Test]
    public async Task ANumberAmongWords_PicksItsOwnPhoto()
    {
        await TellAsync(Somebody("man 1", "red jacket", 0.1));
        await TellAsync(Somebody("woman 2", "blue dress", 0.5));

        var answer = await Tools().AskToldPhoto(Hands, "number 1, please");

        Assert.That(answer, Does.Contain("the man in the red jacket").And.Not.Contain("blue dress"));
    }

    /// <summary>"Man 1" is looked for on the photo that shows him, also when a newer one shows somebody else.</summary>
    [Test]
    public async Task APersonsNumber_FindsThePhotoTheyAreOn()
    {
        await TellAsync(Somebody("man 1", "red jacket", 0.1));
        await TellAsync(Somebody("woman 2", "blue dress", 0.5));

        var answer = await Tools().AskToldPhoto(Hands, "man 1");

        Assert.That(IsCut(), Is.True);
        Assert.That(answer, Does.Contain("the man in the red jacket").And.Not.Contain("blue dress"));
    }

    /// <summary>With several there, nobody is guessed at: the AI hears who can be meant, by their clothes.</summary>
    [Test]
    public async Task WithSeveralThere_ItSaysWhoCanBeMeant_AndReadsNothing()
    {
        await TellAsync(Somebody("man 1", "red jacket", 0.1), Somebody("man 2", "in black", 0.5));

        var answer = await Tools().AskToldPhoto(Hands, "the man");

        Assert.That(_model.Asks, Is.Empty);
        Assert.That(answer, Does.StartWith("Nothing was read.")
            .And.Contain("several people: the man in the red jacket, the man in black.")
            .And.Not.Contain("man 1").And.Not.Contain("man 2"));
    }

    /// <summary>The clothes in the question, or a person's own number, say which of several is cut out.</summary>
    [TestCase("What does the man in the red jacket hold?", "", "the man in the red jacket")]
    [TestCase("What does the man in black hold?", "", "the man in black")]
    [TestCase(Hands, "man 2", "the man in black")]
    public async Task OneOfSeveral_IsFoundByClothesOrNumber(string question, string number, string called)
    {
        await TellAsync(Somebody("man 1", "red jacket", 0.1), Somebody("man 2", "in black", 0.5));

        var answer = await Tools().AskToldPhoto(question, number);

        Assert.That(IsCut(), Is.True);
        Assert.That(answer, Does.Contain($"one person alone: {called}."));
    }

    /// <summary>A place, several at once, or clothes nobody saw need the whole photo, with no asking back.</summary>
    [TestCase("What does the one on the left hold?", "red jacket", "in black")]
    [TestCase("What do both hold in their hands?", "red jacket", "in black")]
    [TestCase(Hands, "", "")]
    public async Task WhereTheWholePhotoIsNeeded_ItIsRead(string question, string first, string second)
    {
        await TellAsync(Somebody("man 1", first, 0.1), Somebody("man 2", second, 0.5));

        var answer = await Tools().AskToldPhoto(question);

        Assert.That(IsCut(), Is.False);
        Assert.That(answer, Does.Contain("A torch.").And.Not.Contain("one person alone"));
    }

    private AskToldPhotoTools Tools() => new(_notes,
        new PictureReader(_model, ReadingLimits.Default, TimeProvider.System), () => true)
    { Opener = _opener };

    /// <summary>Somebody with a box this far from the left, and what they wear; empty when nobody saw that.</summary>
    private static LabelledMark Somebody(string name, string clothes, double left) =>
        new(new PhotoMark(new ViewArea(left, 0.2, 0.1, 0.6), MarkKind.Man, "", "", 0), name) { FewerWords = clothes };

    /// <summary>Tells of a picture with these people on it, under the next number.</summary>
    private async Task TellAsync(params LabelledMark[] people)
    {
        var jpeg = await File.ReadAllBytesAsync(
            RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));
        var photo = new OfferedPhoto(new EyePhoto(jpeg, ""), new LabelledMarks([.. people]));
        Assert.That(_photos.TryKeep(photo), Is.True);
        _notes.Add(new NewsOrigin(NoticingSensors.Radar, photo.Id), Evening, "Somebody is at the gate.");
    }

    /// <summary>Whether the one picture that went to the model was a person cut out, so higher than wide.</summary>
    private bool IsCut()
    {
        var sent = _model.Asks.Single().Messages.SelectMany(message => message.Contents).OfType<DataContent>().Single();
        var size = PictureSize.TryRead(sent.Data.ToArray())!;
        return size.Height > size.Width;
    }
}
