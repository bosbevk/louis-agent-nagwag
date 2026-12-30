using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Offering;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Marking;
using Nagwag.Pictures.Opening;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Offering;

/// <summary>
/// The photo a person asks to see opens with its marks, and whatever goes wrong with those, it opens without them.
/// </summary>
public sealed class MarkedPhotoTests
{
    private static readonly PhotoMark AMan =
        new(new ViewArea(0.25, 0.25, 0.25, 0.5), MarkKind.Man, "", "to see what they are doing", 0);

    private static readonly PhotoMark AShape =
        new(new ViewArea(0.5, 0.75, 0.125, 0.125), MarkKind.Thing, "small dark shape", "it isn't clear", null);

    private static readonly LabelledMarks Somebody = new([new LabelledMark(AMan, "man 1")]);

    private readonly EyePhoto _photo = new(NightPhoto(), "Taken just now.");

    /// <summary>The copy opens in the photo's place, as large as it, and the photo itself stays as it was.</summary>
    [Test]
    public async Task APhotoWithMarks_OpensWithThem()
    {
        var before = _photo.Jpeg.ToArray();
        var screen = new KeptScreen { TakesMarks = true };

        var shown = await ShowAsync(screen, new OfferedPhoto(_photo, Somebody, PeopleSeen.One));

        var (photo, marked) = screen.Marked.Single();
        Assert.Multiple(() =>
        {
            Assert.That((shown, screen.Handed.Count), Is.EqualTo((ShownPhoto.Shown, 0)));
            Assert.That(photo, Is.SameAs(_photo));
            Assert.That(photo.Jpeg.ToArray(), Is.EqualTo(before));
            Assert.That(marked.ToArray(), Is.Not.EqualTo(before));
            Assert.That(PictureSize.TryRead(marked.Span), Is.EqualTo(PictureSize.TryRead(before)));
        });
    }

    /// <summary>
    /// People who were counted and stand in no box are said, and never when nobody was asked for places. With nobody
    /// counted a photo with no box at all is said to have none, and one with a box round a thing only when the reader
    /// couldn't tell.
    /// </summary>
    [TestCase(true, PeopleSeen.One, ShownPhoto.WithNobodyMarked, ShownPhoto.WithNobodyMarked)]
    [TestCase(true, PeopleSeen.MoreThanOne, ShownPhoto.WithNobodyMarked, ShownPhoto.WithNobodyMarked)]
    [TestCase(true, PeopleSeen.None, ShownPhoto.WithNoBox, ShownPhoto.Shown)]
    [TestCase(true, PeopleSeen.CannotTell, ShownPhoto.WithNoBox, ShownPhoto.WithNoBox)]
    [TestCase(false, PeopleSeen.One, ShownPhoto.Shown, ShownPhoto.Shown)]
    public async Task PeopleInNoBox_AreSaid(bool asked, PeopleSeen people, ShownPhoto saidAlone,
        ShownPhoto saidBeside)
    {
        var screen = new KeptScreen { TakesMarks = true };
        var alone = new OfferedPhoto(_photo, asked ? new LabelledMarks([]) : null, people);
        var beside = new OfferedPhoto(_photo,
            asked ? new LabelledMarks([new LabelledMark(AShape, "A")]) : null, people);

        Assert.That((await ShowAsync(screen, alone), await ShowAsync(screen, beside)),
            Is.EqualTo((saidAlone, saidBeside)));
        Assert.That((screen.Handed.Count, screen.Marked.Count), Is.EqualTo(asked ? (1, 1) : (2, 0)));
    }

    /// <summary>
    /// Fewer boxes round people than were listed or counted, or a thing told of on a photo that opened without its
    /// marks, is said too.
    /// </summary>
    [TestCase(1, PeopleSeen.One, false, true, ShownPhoto.Shown)]
    [TestCase(2, PeopleSeen.One, false, true, ShownPhoto.WithSomethingUnmarked)]
    [TestCase(1, PeopleSeen.MoreThanOne, false, true, ShownPhoto.WithSomethingUnmarked)]
    [TestCase(0, PeopleSeen.None, true, true, ShownPhoto.Shown)]
    [TestCase(0, PeopleSeen.None, true, false, ShownPhoto.WithSomethingUnmarked)]
    [TestCase(1, PeopleSeen.One, true, false, ShownPhoto.WithNobodyMarked)]
    public async Task WhatWasToldAndIsntMarked_IsSaid(int listed, PeopleSeen people, bool tellsOfAThing,
        bool takesMarks, ShownPhoto expected)
    {
        LabelledMark[] marks =
        [
            .. listed > 0 ? Somebody.All : [], .. tellsOfAThing ? [new LabelledMark(AShape, "A")] : (LabelledMark[])[]
        ];
        var offered = new OfferedPhoto(_photo, new LabelledMarks(marks), people, listed);

        Assert.That(await ShowAsync(new KeptScreen { TakesMarks = takesMarks }, offered), Is.EqualTo(expected));
    }

    /// <summary>
    /// What was told of and has no mark is named in one line, everybody first. Past three things it is left at that
    /// not everything has one.
    /// </summary>
    [TestCase("cat", 0, "the cat")]
    [TestCase("a thing", 0, "a thing")]
    [TestCase("cat,cup", 0, "the cat and the cup")]
    [TestCase("cat,cup", 1, "everybody, the cat and the cup")]
    [TestCase("cat,cup,bag,box", 0, "")]
    [TestCase("", 1, "")]
    public void WhatHasNoMark_IsNamed(string unplaced, int listed, string named)
    {
        var marks = new LabelledMarks([])
        {
            Unplaced = unplaced.Split(',', StringSplitOptions.RemoveEmptyEntries)
        };

        Assert.That(new OfferedPhoto(_photo, marks, PeopleSeen.None, listed).TellShown(isMarked: false).Unmarked,
            Is.EqualTo(named));
    }

    /// <summary>One drawing runs at a time: asked again while one hangs, the photo opens and no other starts.</summary>
    [Test]
    public async Task WhileADrawingHangs_NoOtherStarts()
    {
        using var never = new ManualResetEventSlim();
        var drawings = 0;
        var screen = new KeptScreen { TakesMarks = true };
        var offered = new OfferedPhotos(WakeLimits.Default, screen, new PhotoOpener(screen, _ =>
        {
            Interlocked.Increment(ref drawings);
            never.Wait(TimeSpan.FromSeconds(30));
            return [];
        }));
        offered.TryKeep(new OfferedPhoto(_photo, Somebody, PeopleSeen.One));
        await offered.TryShowLastAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(20));

        offered.TryKeep(new OfferedPhoto(_photo with { Said = "Another." }, Somebody, PeopleSeen.One));
        await offered.TryShowLastAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(20));
        never.Set();

        Assert.That(drawings, Is.EqualTo(1));
    }

    /// <summary>A photo that can't be drawn on, or a screen that can't take the copy, opens the photo itself.</summary>
    [Test]
    public async Task MarksThatCantBeShown_CostOnlyTheMarks([Values] bool isBroken)
    {
        var screen = new KeptScreen { TakesMarks = isBroken };
        var photo = isBroken ? _photo with { Jpeg = ReadingTry.Sized(2304, 1296) } : _photo;

        var shown = await ShowAsync(screen, new OfferedPhoto(photo, Somebody, PeopleSeen.One));

        Assert.That((shown, screen.Handed.Single()), Is.EqualTo((ShownPhoto.WithNobodyMarked, photo)));
    }

    /// <summary>A drawing that never ends holds the photo back for two seconds and no longer.</summary>
    [Test]
    public async Task ADrawingThatHangs_CostsOnlyTheMarks()
    {
        using var never = new ManualResetEventSlim();
        var screen = new KeptScreen { TakesMarks = true };
        var offered = new OfferedPhotos(WakeLimits.Default, screen, new PhotoOpener(screen, _ =>
        {
            never.Wait(TimeSpan.FromSeconds(30));
            return [];
        }));
        offered.TryKeep(new OfferedPhoto(_photo, Somebody, PeopleSeen.One));

        var shown = await offered.TryShowLastAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(20));
        never.Set();

        Assert.That((shown.How, screen.Handed.Count, screen.Marked.Count),
            Is.EqualTo((ShownPhoto.WithNobodyMarked, 1, 0)));
    }

    /// <summary>A box lies over the photo's own rows, never over its strip, and its label is ours.</summary>
    [Test]
    public void ABox_LiesAboveTheStrip()
    {
        var strip = new StripReply(StripOutcome.PutOn, 61, 1296);
        var photo = new EyePhoto(ReadingTry.Sized(2304, 1357), "Taken just now.") { Strip = strip };
        var whole = new PhotoMark(new ViewArea(0, 0, 1, 1), MarkKind.Thing, "small dark shape", "it isn't clear", null);
        var marks = new LabelledMarks([
            new LabelledMark(AMan, "man 1") { Words = "blue shirt" }, new LabelledMark(whole, "A")
        ]);

        Assert.That(PhotoMarker.FindBoxes(new OfferedPhoto(photo, marks)), Is.EqualTo((LabelledBox[])
        [
            new(new PictureBox(576, 324, 1152, 972), "man 1") { Words = "blue shirt", IsPerson = true },
            new(new PictureBox(0, 0, 2304, 1296), "thing A")
        ]));
    }

    /// <summary>Offers this photo and asks to see it.</summary>
    private static async Task<ShownPhoto> ShowAsync(KeptScreen screen, OfferedPhoto photo)
    {
        var offered = new OfferedPhotos(WakeLimits.Default, screen);
        Assert.That(offered.TryKeep(photo), Is.True);
        return (await offered.TryShowLastAsync(CancellationToken.None)).How;
    }

    /// <summary>A real picture of a night.</summary>
    private static byte[] NightPhoto() => File.ReadAllBytes(
        RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));
}
