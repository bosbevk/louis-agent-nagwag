using System.Globalization;
using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Pictures.Opening;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Reading.Story;

/// <summary>
/// How large the photo of a look goes out, and that a place said of a smaller copy lands on the same spot of the whole
/// photo above its strip.
/// </summary>
public sealed class StoryPictureSizeTests
{
    private const int Side = 640;
    private const int StripRows = 60;

    /// <summary>A real picture, since a smaller copy of it is made.</summary>
    private static readonly byte[] Photo = File.ReadAllBytes(
        RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));

    private static readonly PictureSize Whole = PictureSize.TryRead(Photo)!;

    /// <summary>
    /// He stands in the second quarter across and the third down, in whatever numbers the model counts in the copy it
    /// got, whether that is small or the photo with its strip.
    /// </summary>
    [Test]
    public async Task APlace_LandsOnTheWholePhoto([Values] bool isSmaller, [Values] bool inPixels)
    {
        var rows = Whole.Height - StripRows;
        var (across, down) = isSmaller ? (Side, (double)Side * rows / Whole.Width) : (Whole.Width, rows);
        // In thousandths of all that was sent, the strip with it when it was.
        if (!inPixels) (across, down) = (1000, isSmaller ? 1000 : 1000.0 * rows / Whole.Height);
        var box = string.Create(CultureInfo.InvariantCulture,
            $"[{across / 4},{Math.Round(down / 2)},{across / 2},{Math.Round(down * 3 / 4)}]");
        IPlaceWay way = inPixels ? new SeenLimits(8000, 100_000) : new Thousandths();

        var (story, sent) = await ReadAsync(box, way, Side, isSmaller);

        var area = story.Persons.Single().Area!;
        Assert.Multiple(() =>
        {
            Assert.That(sent.Width, Is.EqualTo(isSmaller ? Side : Whole.Width));
            Assert.That(area.Left, Is.EqualTo(0.25).Within(0.005));
            Assert.That(area.Top, Is.EqualTo(0.5).Within(0.005));
            Assert.That(area.Width, Is.EqualTo(0.25).Within(0.005));
            Assert.That(area.Height, Is.EqualTo(0.25).Within(0.005));
            Assert.That(story.Marks!.Marks.Single().Area, Is.EqualTo(area));
        });
    }

    /// <summary>
    /// A photo goes out as it was taken when no size is set, when it is no longer than that size, and when no smaller
    /// copy can be made of it.
    /// </summary>
    [TestCase(null, true)]
    [TestCase(4000, true)]
    [TestCase(Side, false)]
    public async Task APhotoThatNeedsNoCopy_GoesOutAsItIs(int? side, bool canBeOpened)
    {
        // The same picture broken off can be measured, and no longer drawn.
        var jpeg = canBeOpened ? Photo : Photo[..2000];

        var (_, sent) = await ReadAsync("[]", new Thousandths(), side, isSmaller: true, jpeg);

        Assert.That(sent, Is.EqualTo(Whole));
    }

    /// <summary>The first sight has a small size of its own, and a smaller one set for the looks holds for it too.
    /// </summary>
    [TestCase(null, 1152)]
    [TestCase(Side, Side)]
    [TestCase(2000, 1152)]
    public async Task TheFirstSight_IsNeverLargerThanALook(int? side, int sent)
    {
        var limits = ReadingLimits.Default with { LookSide = side };

        Assert.That(await WidthSentAsync(limits, (reader, picture) =>
            reader.ReadFirstAsync(picture, ReasoningEffort.None, CancellationToken.None)), Is.EqualTo(sent));
    }

    /// <summary>
    /// What a person asks, and a look at full size, get the whole photo, but not from a model that keeps to its size.
    /// </summary>
    [Test]
    public async Task EveryReading_KeepsToTheSize_OnlyWhereItIsSetTo([Values] bool keeps)
    {
        var limits = ReadingLimits.Default with { LookSide = Side, KeepsToLookSide = keeps };
        var stop = CancellationToken.None;
        int[] sent =
        [
            await WidthSentAsync(limits, (reader, picture) => reader.ReadAsync([picture], stop)),
            await WidthSentAsync(limits, (reader, picture) => reader.ReadLookAsync(picture, [], stop)),
            await WidthSentAsync(limits, (reader, picture) =>
                reader.AskAsync(picture, reader.QuestionFrom("Is the gate open?")!, stop)),
            await WidthSentAsync(limits, (reader, picture) => reader.ReadStoryAsync(
                new StoryQuestion([new StoryPicture(picture, "14:00:00")], [], [], ""), StoryLimits.Default, stop))
        ];

        Assert.That(sent, Has.All.EqualTo(keeps ? Side : Whole.Width));
    }

    /// <summary>How wide the photo was that this reading sent. What the model says to it is no answer.</summary>
    private static async Task<int> WidthSentAsync(ReadingLimits limits, Func<PictureReader, PictureToRead, Task> read)
    {
        var model = PretendModel.Saying("no form");
        var reader = new PictureReader(model, limits, TimeProvider.System);

        await Assert.ThatAsync(() => read(reader, new PictureToRead(Photo, null)),
            Throws.TypeOf<ReadingFailedException>());

        var sent = model.Asks.Single().Messages.SelectMany(message => message.Contents).OfType<DataContent>().Single();
        return PictureSize.TryRead(sent.Data.Span)!.Width;
    }

    /// <summary>Has a man with this box read of the photo with a strip under it, and gives the size that went out.
    /// </summary>
    private static async Task<(StoryReading Story, PictureSize Sent)> ReadAsync(string box, IPlaceWay places,
        int? side, bool isSmaller, byte[]? jpeg = null)
    {
        var model = PretendModel.Saying($$"""
            {"people":1,"writing_to_you":false,"persons":[{"kind":"man","spot":"left","box":{{box}}}],"others":[]}
            """);
        var limits = ReadingLimits.Default with { LookSide = side, Places = places };
        var strip = new StripReply(StripOutcome.PutOn, StripRows, Whole.Height - StripRows);
        var picture = new StoryPicture(new PictureToRead(jpeg ?? Photo, strip), "14:00:00");
        var question = new StoryQuestion([picture], [], [], "") { IsSmaller = isSmaller };

        var story = await new PictureReader(model, limits, TimeProvider.System)
            .ReadStoryAsync(question, StoryLimits.Default, CancellationToken.None);
        var sent = model.Asks.Single().Messages.SelectMany(message => message.Contents).OfType<DataContent>().Single();
        return (story, PictureSize.TryRead(sent.Data.Span)!);
    }
}
