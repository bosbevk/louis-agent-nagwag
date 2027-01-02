using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Story;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Lines;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Tests.Photos.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Lines;

/// <summary>
/// A look that fails is told, with whether another follows. The same reason is said again only after a while, another
/// reason at once, and the first look that works again is said too.
/// </summary>
public sealed class FailedLookTests
{
    /// <summary>A turn has longer than any rest here, so the two can be told apart.</summary>
    private static readonly WakeLimits Limits = WakeLimits.Default with { TurnTime = TimeSpan.FromSeconds(90) };

    /// <summary>Each way a reading fails has its own reason, which the log keeps and the line goes by.</summary>
    [TestCase(ReadingFailure.NotTheForm, NoLook.AnswerNotTheForm)]
    [TestCase(ReadingFailure.CutShort, NoLook.AnswerCutShort)]
    [TestCase(ReadingFailure.Refused, NoLook.AnswerRefused)]
    [TestCase(ReadingFailure.TimedOut, NoLook.ReaderTooSlow)]
    [TestCase(ReadingFailure.ModelFailed, NoLook.NotRead)]
    public void AReadingThatFails_HasItsReason(ReadingFailure why, NoLook told) =>
        Assert.That(Troubles.NoReadingFor(why), Is.EqualTo(told));

    /// <summary>
    /// While the sensors notice, each cause is followed by another look after the rest, and the person hears that.
    /// </summary>
    [TestCase(NoLook.AnswerNotTheForm)]
    [TestCase(NoLook.AnswerCutShort)]
    [TestCase(NoLook.AnswerRefused)]
    [TestCase(NoLook.ReaderTooSlow)]
    [TestCase(NoLook.NotRead)]
    [TestCase(NoLook.NoPhoto)]
    public async Task WhileSomebodyStays_AFailedLookIsToldOnce_AndAnotherFollows(NoLook why)
    {
        await using var rig = new AwakeRig(Limits);
        Fail(rig, why);
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();

        await TurnsAsync(rig, 3);

        Assert.That(rig.Told.Select(news => (news.Why, news.TriesAgain)), Is.EqualTo(new[] { ((NoLook?)why, true) }));
    }

    /// <summary>
    /// A turn whose photo nobody read puts none of the model's words on the screen. The program says why in its own,
    /// and the sensors' line is shown.
    /// </summary>
    [TestCase(true, NoLook.AiFailed)]
    [TestCase(false, NoLook.CannotLook)]
    public async Task OfAPhotoNobodyRead_TheModelsWordsAreNeverShown(bool canLook, NoLook why)
    {
        const string words = "No picture available to view. Sensors continue to be triggered but I cannot see what " +
                             "is happening in the room.";
        await using var rig = new AwakeRig(canLook: canLook);
        rig.Model = (_, _) =>
        {
            Assert.That(rig.Turn.TryConclude(Finding.CannotTell, words, CancellationToken.None), Is.True);
            return Task.CompletedTask;
        };
        rig.Move();

        await rig.UntilToldAsync(1);
        await rig.UntilAsync(() => rig.Shown.Count == 1, "The sensors' line");

        Assert.Multiple(() =>
        {
            Assert.That((rig.Told.Single().Why, rig.Told.Single().Said), Is.EqualTo(((NoLook?)why, (string?)null)));
            Assert.That(rig.Withdrawn, Is.Empty);
        });
    }

    /// <summary>With the sensors quiet no look follows by itself, so none is promised.</summary>
    [Test]
    public async Task WithNobodyNoticed_NoOtherLookIsPromised()
    {
        await using var rig = new AwakeRig();
        Fail(rig, NoLook.NotRead);
        rig.Move();

        await rig.UntilToldAsync(1);

        Assert.That(rig.Told.Single().TriesAgain, Is.False);
    }

    /// <summary>A reason that goes on is said again after ten minutes, and another one at once.</summary>
    [Test]
    public async Task TheSameReasonIsSaidAgainAfterAWhile_AndAnotherOneAtOnce()
    {
        await using var rig = new AwakeRig(Limits);
        Fail(rig, NoLook.AnswerNotTheForm);
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        await TurnsAsync(rig, 2);

        // The line reads the same, so it is no other reason.
        Fail(rig, NoLook.AnswerCutShort);
        await TurnsAsync(rig, 4);
        var toldBefore = rig.Told.Count;

        Fail(rig, NoLook.ReaderTooSlow);
        await TurnsAsync(rig, 6);
        // In steps, since a jump of ten minutes with no look would end the visit.
        await rig.UntilAsync(() =>
        {
            if (rig.Told.Count >= 3) return true;
            rig.PassBetweenTurns(TimeSpan.FromSeconds(10));
            return false;
        }, "The reason once more");

        Assert.Multiple(() =>
        {
            Assert.That(toldBefore, Is.EqualTo(1));
            Assert.That(rig.Told.Select(news => news.Why), Is.EqualTo(new NoLook?[]
            {
                NoLook.AnswerNotTheForm, NoLook.ReaderTooSlow, NoLook.ReaderTooSlow
            }));
            Assert.That(rig.Told[2].MovementAt - rig.Told[1].MovementAt,
                Is.GreaterThanOrEqualTo(WakeLimits.Default.NoLookToldAgainAfter));
        });
    }

    /// <summary>The first look that works after a told failure says that he sees again, once.</summary>
    [Test]
    public async Task ALookThatWorksAgain_IsSaidOnce()
    {
        await using var rig = new AwakeRig(Limits);
        Fail(rig, NoLook.NotRead);
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        await TurnsAsync(rig, 1);

        rig.Model = (_, _) => rig.SayAsync("A man sits at the desk.");
        await TurnsAsync(rig, 4);

        Assert.That(rig.Told.Count(news => news.Why == NoLook.SeesAgain), Is.EqualTo(1));
        Assert.That(rig.Told[1].Why, Is.EqualTo(NoLook.SeesAgain), "before the look's own words");
    }

    /// <summary>
    /// Reasons that take turns, with looks that work between them, are each said once in their time, and that he sees
    /// again once, so a row that flaps fills no screen. A new visit hears its reason afresh.
    /// </summary>
    [Test]
    public void InARowThatFlaps_EachReasonIsSaidOnce_AndThatItSeesAgainOnce()
    {
        var clock = new FakeTimeProvider();
        var book = new TroubleBook(TimeSpan.FromMinutes(10), clock);
        NoLook?[] looks =
        [
            NoLook.ReaderTooSlow, null, NoLook.AnswerNotTheForm, NoLook.ReaderTooSlow, null, NoLook.AnswerCutShort,
            NoLook.ReaderTooSlow, null
        ];

        var row = Say(looks);
        clock.Advance(TimeSpan.FromMinutes(10));
        var later = Say(NoLook.ReaderTooSlow, null);
        book.Forget();
        var nextVisit = Say(NoLook.ReaderTooSlow, null);

        NoLook[] once = [NoLook.ReaderTooSlow, NoLook.SeesAgain];
        Assert.Multiple(() =>
        {
            Assert.That(row, Is.EqualTo((NoLook[])[.. once, NoLook.AnswerNotTheForm]));
            Assert.That(later, Is.EqualTo(once));
            Assert.That(nextVisit, Is.EqualTo(once));
        });

        List<NoLook> Say(params NoLook?[] row)
        {
            var said = new List<NoLook>();
            foreach (var look in row)
            {
                if (look is { } why && book.FindTold(why) is { } told) said.Add(told);
                if (look is null && book.NoteLooked(saw: true)) said.Add(NoLook.SeesAgain);
                clock.Advance(TimeSpan.FromSeconds(20));
            }

            return said;
        }
    }

    /// <summary>
    /// One photo that didn't come says nothing of the camera. Only a second miss in a row does, in whichever visit it
    /// is, and any photo that came between them begins the count again.
    /// </summary>
    [Test]
    public void OnlyASecondMissInARow_SaysToCheckTheCamera()
    {
        var book = new TroubleBook(TimeSpan.FromMinutes(10), new FakeTimeProvider());

        var isFirst = book.IsFirstMiss(NoLook.NoPhoto);
        var first = book.FindTold(NoLook.NoPhoto);
        var seesAgain = book.NoteLooked(saw: true);
        var afterAPhoto = book.FindTold(NoLook.NoPhoto);
        book.NotePhoto();
        var afterOneBeside = book.FindTold(NoLook.NoPhoto);
        book.FindTold(NoLook.ReaderTooSlow);
        var afterOneNobodyRead = book.FindTold(NoLook.NoPhoto);
        book.Forget();
        var isSecondFirst = book.IsFirstMiss(NoLook.NoPhoto);
        var nextVisit = book.FindTold(NoLook.NoPhoto);

        Assert.That((isFirst, isSecondFirst), Is.EqualTo((true, false)));
        Assert.That((first, seesAgain, afterAPhoto, afterOneBeside, afterOneNobodyRead, nextVisit),
            Is.EqualTo(((NoLook?)null, false, (NoLook?)null, (NoLook?)null, (NoLook?)null, (NoLook?)NoLook.NoPhoto)));
    }

    /// <summary>
    /// A photo the camera refuses and one that doesn't come count together, whichever is first. A camera that others
    /// had is no miss, and after a photo the count begins again.
    /// </summary>
    [TestCase(NoLook.Refused, NoLook.Refused, NoLook.Refused)]
    [TestCase(NoLook.Refused, NoLook.NoPhoto, NoLook.Refused)]
    [TestCase(NoLook.NoPhoto, NoLook.Refused, null)]
    public void ARefusedPhotoAndOneThatNeverCame_CountTogether(NoLook first, NoLook second, NoLook? toldFirst)
    {
        var clock = new FakeTimeProvider();
        var book = new TroubleBook(TimeSpan.FromMinutes(10), clock);

        NoLook?[] told =
        [
            book.FindTold(first), book.FindTold(NoLook.CameraBusy), book.FindTold(second), book.FindTold(first),
            book.FindTold(second)
        ];
        book.NotePhoto();
        clock.Advance(TimeSpan.FromMinutes(10));

        Assert.That(told, Is.EqualTo((NoLook?[])[toldFirst, NoLook.CameraBusy, NoLook.NoPhoto, null, null]));
        Assert.That(book.FindTold(first), Is.EqualTo(toldFirst), "one miss after a photo says little again");
    }

    /// <summary>
    /// Once the first word said who is there, a turn that ends with no reading says nothing: that it couldn't tell
    /// would take that line back. The log keeps the cause, and the sensors' line is shown.
    /// </summary>
    [Test]
    public async Task AfterWhoIsThereWasSaid_ATurnWithNoReadingSaysNothing()
    {
        var camera = new StagedCamera
        {
            Still = File.ReadAllBytes(RepositoryFolder.PathOf(
                "src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"))
        };
        var photographer = new EyePhotographer(camera.OpenAsync, PhotoLimits.Default, camera.Clock);
        var model = PretendModel.Saying("""{"count":1,"who":"man","where":"left","sure":true}""");
        var reader = new PictureReader(model, ReadingLimits.Default, TimeProvider.System);
        await using var rig = new AwakeRig(visitIsTold: false,
            first: _ => new FirstLook(photographer, reader, EventPhotoLimits.Default));
        rig.Model = (_, _) =>
        {
            Assert.That(rig.Turn.TryConclude(Finding.CannotTell, "I see nothing.", CancellationToken.None), Is.True);
            return Task.CompletedTask;
        };

        rig.Move();
        await rig.UntilAsync(() => rig.Log.Lines.Any(line => line.Text.Contains("ai_failed")), "The cause in the log");

        Assert.Multiple(() =>
        {
            Assert.That(rig.Told.Select(news => (news.Why, news.First?.Count)),
                Is.EqualTo(new[] { ((NoLook?)null, (int?)1) }));
            Assert.That(rig.Shown, Has.Count.EqualTo(1));
        });
    }

    private static void Fail(AwakeRig rig, NoLook why) => rig.Model = (_, _) =>
    {
        rig.Turn.NoteTrouble(why, eyeSaid: null, CancellationToken.None);
        return Task.CompletedTask;
    };

    /// <summary>Lets the rest after each failed look pass until the model was woken this often.</summary>
    private static Task TurnsAsync(AwakeRig rig, int turns) => rig.UntilAsync(() =>
    {
        if (rig.Calls.Count >= turns && rig.Log.Lines.Count >= turns) return true;
        rig.PassBetweenTurns(TimeSpan.FromSeconds(1));
        return false;
    }, $"Turn {turns}");
}
