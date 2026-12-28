using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Tests.Photos;

/// <summary>
/// What an Eye's two answers about one picture are read as. Only the one picture that was taken, whole, is a photo, and
/// a reply that is wrong in one way alone is refused.
/// </summary>
public sealed class TakenPictureTests
{
    private const string Address = "nagwag://camera/front/frames/one";

    /// <summary>The Eye's sentence about a picture.</summary>
    private const string Sentence = "Taken at 2026-12-24T20:15:00Z, facing pan -17 and tilt 4 degrees.";

    /// <summary>Far more than an Eye has to say.</summary>
    private static readonly string AMebibyteOfWords = new('a', 1024 * 1024);

    /// <summary>The smallest thing that starts and ends as a JPEG does, with something in between.</summary>
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 0xFF, 0xD9];

    /// <summary>
    /// Answers to a picture that was taken, and to its fetch, each pair right but for the one thing it is named for.
    /// </summary>
    private static readonly TestCaseData[] WrongInOneWay =
    [
        Pair("NoLink", Taken(), Fetched(Picture(Jpeg))),
        Pair("TwoLinks", Taken(Link(Jpeg.Length), Link(Jpeg.Length)), Fetched(Picture(Jpeg))),
        Pair("NoSize", Taken(Link(null)), Fetched(Picture(Jpeg))),
        Pair("ASizeTooSmall", Taken(Link(Jpeg.Length - 1)), Fetched(Picture(Jpeg))),
        Pair("ASizeTooLarge", Taken(Link(Jpeg.Length + 1)), Fetched(Picture(Jpeg))),
        Pair("NoPicture", Taken(Link(Jpeg.Length)), Fetched()),
        Pair("TwoPictures", Taken(Link(Jpeg.Length)), Fetched(Picture(Jpeg), Picture(Jpeg))),
        Pair("TextForAPicture", Taken(Link(Jpeg.Length)), Fetched(Words())),
        Pair("NotBase64", Taken(Link(Jpeg.Length)), Fetched(Garbled())),
        Pair("AnotherAddress", Taken(Link(Jpeg.Length)), Fetched(Picture(Jpeg, "nagwag://camera/front/frames/two"))),
        Pair("TheAddressInCapitals", Taken(Link(Jpeg.Length)), Fetched(Picture(Jpeg, Address.ToUpperInvariant()))),
        Pair("AWrongFirstByte", Taken(Link(Jpeg.Length)), Fetched(Picture(JpegWith(0, 0xFE)))),
        Pair("AWrongSecondByte", Taken(Link(Jpeg.Length)), Fetched(Picture(JpegWith(1, 0xD9)))),
        Pair("AWrongThirdByte", Taken(Link(Jpeg.Length)), Fetched(Picture(JpegWith(2, 0xFE)))),
        Pair("AWrongLastByteButOne", Taken(Link(Jpeg.Length)), Fetched(Picture(JpegWith(7, 0xFE)))),
        Pair("AWrongLastByte", Taken(Link(Jpeg.Length)), Fetched(Picture(JpegWith(8, 0xD8))))
    ];

    /// <summary>
    /// The pair the cases above each change in one way is read as it stands, byte for byte, with the Eye's sentence.
    /// </summary>
    [Test]
    public void ThePictureThatWasTaken_IsThePhoto()
    {
        var taken = TakenPicture.Of(Taken(Link(Jpeg.Length)), PhotoLimits.Default);
        var photo = taken.ReadPhoto(Fetched(Picture(Jpeg)));

        Assert.Multiple(() =>
        {
            Assert.That(taken.Address, Is.EqualTo(Address), "where it is fetched");
            Assert.That(photo.Jpeg.ToArray(), Is.EqualTo(Jpeg));
            Assert.That(photo.Said, Is.EqualTo(Sentence));
        });
    }

    /// <summary>
    /// The strip the Eye tells of goes with the photo only when its rows and the photo's make the picture's own height.
    /// The plain photo, a picture one row off and one that doesn't say its height all come without it.
    /// </summary>
    [TestCase(1357, true)]
    [TestCase(1296, false)]
    [TestCase(1356, false)]
    [TestCase(1358, false)]
    [TestCase(null, false)]
    public void TheStripTheEyeTells_IsBelievedByThePicturesOwnHeight(int? height, bool isBelieved)
    {
        var strip = new StripReply(StripOutcome.PutOn, 61, 1296);

        var photo = PhotoWith(strip, height is { } rows ? JpegOfHeight(rows) : Jpeg);

        Assert.That(photo.Strip, Is.EqualTo(isBelieved ? strip : null));
    }

    /// <summary>Rows far past any picture's add up to no height by mistake.</summary>
    [Test]
    public void RowsPastAnyPicture_AreNotBelieved()
    {
        var strip = new StripReply(StripOutcome.PutOn, int.MaxValue, int.MaxValue);

        Assert.That(PhotoWith(strip, JpegOfHeight(65534)).Strip, Is.Null);
    }

    /// <summary>Why the Eye put no strip on is kept, since the person is told of it.</summary>
    [Test]
    public void AStripThatWasntPutOn_KeepsItsReason()
    {
        var without = StripReply.WithoutStrip(StripOutcome.NotPutOn);

        Assert.That(PhotoWith(without, JpegOfHeight(1296)).Strip, Is.EqualTo(without));
    }

    /// <summary>Anything but the one picture that was taken is no photo, whichever of its marks is wrong.</summary>
    [TestCaseSource(nameof(WrongInOneWay))]
    public void AReplyWrongInOneWay_IsNoPhoto(CallToolResult answer, ReadResourceResult fetched) =>
        Assert.That(FailureOf(() => TakenPicture.Of(answer, PhotoLimits.Default).ReadPhoto(fetched))?.Why,
            Is.EqualTo(PhotoFailure.NotAPhoto));

    /// <summary>
    /// A refusal gives the Eye's own words on, whole. What the failure writes of itself, on a log say, has none of
    /// them.
    /// </summary>
    [Test]
    public void ARefusal_GivesTheEyesOwnWordsOn()
    {
        const string words = "The camera is taking a picture. Ask again once it has taken it.";

        var failure = FailureOf(() => TakenPicture.Of(Refusal(words), PhotoLimits.Default));

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.Refused));
            Assert.That(failure?.Said, Is.EqualTo(words));
            Assert.That(failure?.ToString(), Does.Contain(nameof(PhotoFailedException)));
            Assert.That(failure?.ToString(), Does.Not.Contain("taking a picture"));
            Assert.That(failure?.ToString(), Does.Not.Contain("Ask again"));
            Assert.That(failure?.InnerException, Is.Null);
        });
    }

    /// <summary>An answer marked as an error is a refusal, even with a link to a picture in it.</summary>
    [Test]
    public void AnErrorWithALink_IsARefusal()
    {
        var answer = Taken(Link(Jpeg.Length));
        answer.IsError = true;

        Assert.That(FailureOf(() => TakenPicture.Of(answer, PhotoLimits.Default))?.Why,
            Is.EqualTo(PhotoFailure.Refused));
    }

    /// <summary>
    /// A refusal whose code says that the Eye's state changed is a cut-off, and none of the Eye's words come with it.
    /// </summary>
    [Test]
    public void ARefusalByAChangeOfState_IsACutOff()
    {
        var answer = Refusal("The camera's state changed while this call ran; ask again.");
        answer.Meta = RefusalNote.MetaOf(ToolRefusal.StateChanged);

        var failure = FailureOf(() => TakenPicture.Of(answer, PhotoLimits.Default));

        Assert.Multiple(() =>
        {
            Assert.That(TakenPicture.CodeOf(answer), Is.EqualTo(ToolRefusal.StateChanged));
            Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.CutOff));
            Assert.That(failure?.Said, Is.Null);
        });
    }

    /// <summary>The code beside a picture that was taken changes nothing, and the photo stays.</summary>
    [Test]
    public void ACodeBesideAPicture_ChangesNothing()
    {
        var answer = Taken(Link(Jpeg.Length));
        answer.Meta = RefusalNote.MetaOf(ToolRefusal.StateChanged);

        var photo = TakenPicture.Of(answer, PhotoLimits.Default).ReadPhoto(Fetched(Picture(Jpeg)));

        Assert.That(TakenPicture.CodeOf(answer), Is.Null);
        Assert.That(photo.Jpeg.ToArray(), Is.EqualTo(Jpeg));
    }

    /// <summary>
    /// However much an Eye says of its picture, only the start of it is kept, and the photo is still the photo.
    /// </summary>
    [Test]
    public void AMebibyteOfWords_IsCutAndThePhotoStays()
    {
        var answer = Taken(Link(Jpeg.Length));
        answer.Content = [answer.Content[0], new TextContentBlock { Text = AMebibyteOfWords }];

        var photo = TakenPicture.Of(answer, PhotoLimits.Default).ReadPhoto(Fetched(Picture(Jpeg)));

        Assert.Multiple(() =>
        {
            Assert.That(photo.Said, Is.EqualTo(new string('a', 500)));
            Assert.That(photo.Jpeg.ToArray(), Is.EqualTo(Jpeg));
        });
    }

    /// <summary>
    /// A refusal's words are cut at the same place, and it is still a refusal. An emoji counts as one letter, though
    /// .NET keeps it as two.
    /// </summary>
    [TestCase("a", TestName = "AMebibyteOfRefusal_IsCut")]
    [TestCase("🌙", TestName = "AMebibyteOfRefusal_IsCutBetweenEmoji")]
    public void AMebibyteOfRefusal_IsCut(string letter)
    {
        var words = string.Concat(Enumerable.Repeat(letter, 1024 * 1024));

        var failure = FailureOf(() => TakenPicture.Of(Refusal(words), PhotoLimits.Default));

        Assert.Multiple(() =>
        {
            Assert.That(failure?.Why, Is.EqualTo(PhotoFailure.Refused));
            Assert.That(failure?.Said, Is.EqualTo(string.Concat(Enumerable.Repeat(letter, 500))));
        });
    }

    /// <summary>
    /// What would drive a screen or turn a line round is no part of the words: each such character becomes a space.
    /// An emoji and an accented letter are words like any other.
    /// </summary>
    [TestCase("\e[2JAll is well.", " [2JAll is well.", TestName = "Said_AnEscapeCode")]
    [TestCase("All\r\nis\twell.", "All  is well.", TestName = "Said_TwoLines")]
    [TestCase("All\u202eis\u2028well.\u009b", "All is well. ", TestName = "Said_TheHiddenOnes")]
    [TestCase("Môre 🌙.", "Môre 🌙.", TestName = "Said_WordsAsTheyAre")]
    public void WhatDrivesAScreen_IsTakenOut(string words, string said)
    {
        var failure = FailureOf(() => TakenPicture.Of(Refusal(words), PhotoLimits.Default));

        // Compared letter by letter, since a hidden one doesn't count when text is compared as a reader sees it.
        Assert.That(failure?.Said?.ToCharArray(), Is.EqualTo(said.ToCharArray()));
    }

    /// <summary>The photo when the Eye tells this of its strip and the fetch brings this picture.</summary>
    private static EyePhoto PhotoWith(StripReply strip, byte[] jpeg)
    {
        var takenAt = new DateTimeOffset(2026, 12, 24, 20, 15, 0, TimeSpan.Zero);
        var link = Link(jpeg.Length);
        link.Meta = new FrameReply(takenAt, null, IsAdjusted: false, PictureReading.NotSaid, strip).WriteMeta();
        return TakenPicture.Of(Taken(link), PhotoLimits.Default).ReadPhoto(Fetched(Picture(jpeg)));
    }

    /// <summary>The start of a JPEG that says it is this many rows high, and its end.</summary>
    private static byte[] JpegOfHeight(int rows) =>
        [0xFF, 0xD8, 0xFF, 0xC0, 0, 7, 8, (byte)(rows >> 8), (byte)rows, 9, 0, 0xFF, 0xD9];

    /// <summary>The two answers of one picture, under a name.</summary>
    private static TestCaseData Pair(string name, CallToolResult answer, ReadResourceResult fetched) =>
        new TestCaseData(answer, fetched).SetName($"NoPhoto_{name}");

    /// <summary>The picture tool's answer: these links, and the sentence about the picture.</summary>
    private static CallToolResult Taken(params ResourceLinkBlock[] links) =>
        new() { Content = [.. links, new TextContentBlock { Text = Sentence }] };

    /// <summary>The picture tool saying no, in these words.</summary>
    private static CallToolResult Refusal(string words) =>
        new()
        {
            Content = [new TextContentBlock { Text = words }],
            IsError = true
        };

    /// <summary>A link to the picture that was taken, with this size.</summary>
    private static ResourceLinkBlock Link(long? size) =>
        new()
        {
            Uri = Address,
            Name = "one",
            Size = size
        };

    /// <summary>What the fetch brought.</summary>
    private static ReadResourceResult Fetched(params ResourceContents[] contents) => new() { Contents = [.. contents] };

    /// <summary>These bytes as the picture at this address.</summary>
    private static BlobResourceContents Picture(byte[] jpeg, string address = Address) =>
        BlobResourceContents.FromBytes(jpeg, address, "image/jpeg");

    /// <summary>A text where the picture should stand.</summary>
    private static TextResourceContents Words() =>
        new()
        {
            Uri = Address,
            Text = "a night picture"
        };

    /// <summary>A picture whose bytes can't be read back.</summary>
    private static BlobResourceContents Garbled() =>
        new()
        {
            Uri = Address,
            Blob = "*** no picture ***"u8.ToArray()
        };

    /// <summary>The JPEG with one byte changed.</summary>
    private static byte[] JpegWith(int place, byte value)
    {
        byte[] changed = [.. Jpeg];
        changed[place] = value;
        return changed;
    }

    /// <summary>Why this gave no photo, or none when it gave one.</summary>
    private static PhotoFailedException? FailureOf(Func<object> read)
    {
        try
        {
            read();
            return null;
        }
        catch (PhotoFailedException failure)
        {
            return failure;
        }
    }
}
