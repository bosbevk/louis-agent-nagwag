using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;

/// <summary>
/// A turn that the AI never ended, since it hung, broke or went over what it may use, though its photo was read. People
/// in that photo still reach the person, by the program's own sentence, and are told of once.
/// </summary>
public sealed class UnendedTurnTests
{
    /// <summary>
    /// Somebody seen is told of with the photo to open, whether the turn broke or just stopped. The person hears of no
    /// failure, so the next turn isn't told that they did.
    /// </summary>
    [Test]
    public async Task SomebodySeen_IsToldOfByTheProgram([Values] bool breaks,
        [Values(PeopleSeen.One, PeopleSeen.MoreThanOne)] PeopleSeen people)
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, stop) => See(rig, people, breaks, stop);
        var at = rig.Move();
        await rig.UntilToldAsync(1);
        rig.Model = (_, _) => rig.SayAsync("A man stands at the gate.", people: people);
        rig.MoveAfter(minutes: 2);
        await rig.UntilToldAsync(2);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Told[0], Is.EqualTo(
                new AwakeNews(at, Said: null, Why: null, HasPhoto: true, Sees: people)));
            Assert.That((rig.Told[1].Said, rig.Shown.Count), Is.EqualTo(("A man stands at the gate.", 0)));
            Assert.That((rig.Calls[1].LastFailed, rig.Calls[1].Before), Is.EqualTo((false, (ToldBefore?)null)));
            Assert.That(rig.Log.Lines.Select(line => line.Text),
                Has.One.EndsWith("it never ended its turn, so the program went by the people in the photo."));
        });
    }

    /// <summary>
    /// Whoever the person was told of already isn't told of again, however many turns come to no end, and what the AI
    /// said last stays its note.
    /// </summary>
    [Test]
    public async Task SomebodyToldOf_IsNotToldOfAgain()
    {
        await using var rig = new AwakeRig();
        rig.Move();
        await rig.UntilToldAsync(1);
        rig.Model = (_, stop) => See(rig, PeopleSeen.One, breaks: false, stop);
        rig.MoveAfter(minutes: 2);
        await rig.UntilWokenAsync(2);
        rig.MoveAfter(minutes: 5);
        await rig.UntilWokenAsync(3);
        rig.Model = (_, stop) => See(rig, PeopleSeen.MoreThanOne, breaks: false, stop);
        rig.MoveAfter(minutes: 5);
        await rig.UntilToldAsync(2);

        Assert.That(rig.Told.Select(news => news.Sees), Is.EqualTo(new PeopleSeen?[] { null, PeopleSeen.MoreThanOne }));
        Assert.That((rig.Calls[3].Before!.Said, rig.Calls[3].LastFailed, rig.Shown.Count),
            Is.EqualTo(("A man sits at the desk.", false, 0)));
    }

    /// <summary>A photo that shows nobody, or that nobody can tell of, leaves it a turn that failed.</summary>
    [TestCase(PeopleSeen.None)]
    [TestCase(PeopleSeen.CannotTell)]
    public async Task NobodySeenForSure_IsAFailedTurn(PeopleSeen people)
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, stop) => See(rig, people, breaks: true, stop);
        rig.Move();
        await rig.UntilToldAsync(1);

        Assert.That((rig.Told.Single().Why, rig.Told.Single().HasPhoto, rig.Shown.Count),
            Is.EqualTo(((NoLook?)NoLook.AiFailed, false, 1)));
    }

    /// <summary>A turn that has its photo read and comes to no end, by a fault or without one.</summary>
    private static Task See(AwakeRig rig, PeopleSeen people, bool breaks, CancellationToken stop)
    {
        rig.Turn.TakePhoto(stop);
        rig.Turn.NoteSeen(EventPhotosRig.APhoto, new PictureReading([], [], people, false), stop);
        return breaks ? Task.FromException(new InvalidOperationException()) : Task.CompletedTask;
    }
}
