using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Lines;

/// <summary>
/// A look that fails is told, with whether another follows. The same reason is said again only after a while, another
/// reason at once, and the first look that works again is said too.
/// </summary>
public sealed class FailedLookTests
{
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
        await using var rig = new AwakeRig();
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
        await using var rig = new AwakeRig();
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
            rig.Clock.Advance(TimeSpan.FromSeconds(10));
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
        await using var rig = new AwakeRig();
        Fail(rig, NoLook.NotRead);
        rig.Watch.Hear(SensorsNow.Notices);
        rig.Move();
        await TurnsAsync(rig, 1);

        rig.Model = (_, _) => rig.SayAsync("A man sits at the desk.");
        await TurnsAsync(rig, 4);

        Assert.That(rig.Told.Count(news => news.Why == NoLook.SeesAgain), Is.EqualTo(1));
        Assert.That(rig.Told[1].Why, Is.EqualTo(NoLook.SeesAgain), "before the look's own words");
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
        rig.Clock.Advance(TimeSpan.FromSeconds(1));
        return false;
    }, $"Turn {turns}");
}
