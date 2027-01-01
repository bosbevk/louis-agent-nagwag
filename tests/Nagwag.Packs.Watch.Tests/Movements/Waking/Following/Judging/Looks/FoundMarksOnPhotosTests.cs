using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Closer;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Closer;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Looks;

/// <summary>
/// The photo the watch offers has the finder's boxes on it when the reader gives no places, and no other photo has.
/// </summary>
public sealed class FoundMarksOnPhotosTests
{
    private static readonly SpottedBox ACar =
        new(SpottedKind.Vehicle, new ViewArea(0.6, 0.3, 0.3, 0.3), 0.6) { Name = "car" };

    /// <summary>He stands in the finder's box by his clothes, and the car nobody spoke of has one too.</summary>
    [Test]
    public async Task ThePhotoOfTheWatch_HasTheFindersBoxes()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Finder.Vehicles = [ACar];
        rig.Follow.Show(FollowRig.AMan());

        await rig.LookToTheEndAsync();

        var marks = rig.Follow.Rig.Offered.LastOffer!.Marks!;
        Assert.That(marks.All.Select(mark => (mark.Title, mark.Words, mark.Mark.Area)), Is.EqualTo(new[]
        {
            ("black hoodie", "sitting", JudgeRig.Person.Area), ("car", "", ACar.Area)
        }));
    }

    /// <summary>
    /// A bag has its box on the offered photo and is kept with it. The person and the AI both read just what they would
    /// without it.
    /// </summary>
    [Test]
    public async Task ABag_HasItsBox_AndIsNoNews()
    {
        var bag = new SpottedThing(ThingKind.Backpack, new ViewArea(0.6, 0.6, 0.1, 0.2), 0.8);
        await using var without = await LookAsync([]);
        await using var with = await LookAsync([bag]);

        Assert.That(with.Follow.Rig.Offered.LastOffer!.Marks!.All.Select(mark => mark.Title),
            Is.EqualTo(new[] { "black hoodie", "backpack" }));
        Assert.That(with.Records.Select(read => read.Found).OfType<FoundInPhoto>().First().Things,
            Is.EqualTo(new[] { PhotoFind.Of(bag) }));
        Assert.That(with.Follow.Steps, Is.EqualTo(without.Follow.Steps).And.Not.Empty);
        Assert.That(with.Follow.Rig.Calls.Select(call => call.Looked),
            Is.EqualTo(without.Follow.Rig.Calls.Select(call => call.Looked)).And.Not.Empty);
    }

    /// <summary>A bag where nobody is wakes nobody and tells nothing, just as an empty view.</summary>
    [Test]
    public async Task ABagAlone_IsAnEmptyView()
    {
        await using var without = await LookAsync([], isEmpty: true);
        await using var with = await LookAsync(
            [new SpottedThing(ThingKind.Backpack, new ViewArea(0.6, 0.6, 0.1, 0.2), 0.8)], isEmpty: true);

        Assert.That(with.Follow.Steps, Is.EqualTo(without.Follow.Steps));
        Assert.That(with.Follow.Rig.Calls.Select(call => call.Looked),
            Is.EqualTo(without.Follow.Rig.Calls.Select(call => call.Looked)));
        Assert.That(with.Verdicts.Select(one => one.Verdict), Is.EqualTo(without.Verdicts.Select(one => one.Verdict)));
    }

    /// <summary>One whole look at a man, or at nobody, with these things lying there.</summary>
    private static async Task<JudgeRig> LookAsync(SpottedThing[] things, bool isEmpty = false)
    {
        var rig = isEmpty ? new JudgeRig() : new JudgeRig(null, JudgeRig.Person);
        rig.Finder.Things = things;
        rig.Follow.Show(isEmpty ? FollowRig.Nobody : FollowRig.AMan());
        // An empty view is told nobody, so there its look ends without a line.
        await (isEmpty ? rig.Follow.LookAsync() : rig.LookToTheEndAsync());
        return rig;
    }

    /// <summary>
    /// The AI that answers asks for a closer look at him by his id, and the reader gets the part of the photo with the
    /// finder's box of him. The AI gets words alone, and none of letters.
    /// </summary>
    [TestCase("P1", 0.1)]
    [TestCase("car", 0.6)]
    public async Task ACloserLook_CutsOutTheFindersBox(string place, double left)
    {
        var cutter = new KeptCutter();
        var model = new PretendModel(_ => LookRig.Reply(LookRig.Answer));
        var reader = new PictureReader(model, ReadingLimits.Default with { Places = null }, TimeProvider.System);
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        var (turn, told) = (rig.Follow.Rig.Turn, "");
        rig.Finder.Vehicles = [ACar];
        rig.Follow.Show(FollowRig.AMan());
        rig.Follow.Rig.Model = async (_, stop) =>
        {
            told = await new LookCloserTools(turn, reader, cutter.Cut).LookCloser(place, "What is that?",
                cancellationToken: stop);
            turn.TryConclude(Finding.NothingNew, "", stop);
        };

        await rig.LookToTheEndAsync();

        var size = PictureSize.TryRead(rig.Follow.Camera.Still)!;
        Assert.That(cutter.Orders.Single().Order.Light!.Left, Is.EqualTo(left * size.Width).Within(1));
        Assert.That(model.Asks.Single().Messages.SelectMany(message => message.Contents).OfType<DataContent>()
            .Single().Data.ToArray(), Is.EqualTo(KeptCutter.Cutting));
        Assert.That(told, Does.Contain("a crowbar"));
        Assert.That(rig.Follow.Rig.Calls[^1].Looked, Does.Contain("LookCloser, by their labels: P1, car.")
            .And.Not.Contain("letter"));
    }

    /// <summary>A finder that fails leaves the photo as it was taken.</summary>
    [Test]
    public async Task WithAFinderThatFails_ThePhotoIsPlain()
    {
        await using var rig = new JudgeRig(null, JudgeRig.Person);
        rig.Finder.Failure = new InvalidOperationException();
        rig.Follow.Show(FollowRig.AMan());

        await rig.LookToTheEndAsync();

        Assert.That(rig.Follow.Rig.Offered.LastOffer!.Marks, Is.Null);
    }
}
