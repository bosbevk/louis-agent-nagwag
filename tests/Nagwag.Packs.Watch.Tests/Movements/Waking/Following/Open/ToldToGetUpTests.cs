using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Open;

/// <summary>
/// Once the person was told to get up, that is open for the whole visit and for one that follows soon. What calms is
/// cut from then on, and a look that failed stays one.
/// </summary>
public sealed class ToldToGetUpTests
{
    private const string GetUp = "Get up and look now. Man 1 is at your bakkie, trying the door.";
    private const string YouTold = "Still open: you told the person to get up at ";

    /// <summary>
    /// The words are enough, and so is the AI's own mark with others. Without a thing on the list the AI hears of the
    /// "get up" itself.
    /// </summary>
    [TestCase(GetUp, false, true)]
    [TestCase("Somebody lies hurt at your gate.", true, true)]
    [TestCase("Man 1 sits at the desk. No need to get up.", false, false)]
    public async Task AGetUp_IsOpenFromThenOn(string words, bool getUp, bool isOpen)
    {
        await using var visit = new FollowRig();
        await TellAsync(visit, words, getUp);
        await visit.SayNothingAsync(FollowRig.AMan("reads", like: 1));

        Assert.That(visit.Rig.Calls, Has.Count.EqualTo(2));
        Assert.That(visit.Rig.Calls[^1].Looked!.StartsWith(YouTold, StringComparison.Ordinal), Is.EqualTo(isOpen));
    }

    /// <summary>A "get up" that no line told isn't open, since the person never read it.</summary>
    [Test]
    public async Task AGetUpNobodyRead_IsNotOpen()
    {
        await using var visit = new FollowRig();
        visit.Show(FollowRig.AMan());
        visit.Rig.Model = (_, stop) =>
        {
            visit.Rig.Turn.TryConclude(Finding.NothingNew, "", true, stop);
            return Task.CompletedTask;
        };
        await visit.LookAsync();

        Assert.That(visit.Story.Open.IsOpen, Is.False);
    }

    /// <summary>What calms in the same answer as the "get up" is cut too.</summary>
    [Test]
    public async Task CalmingWordsBesideAGetUp_AreCut()
    {
        await using var visit = new FollowRig();
        await TellAsync(visit, $"{GetUp} Nothing to worry about.", getUp: false);

        Assert.That(visit.Lines[^1], Is.EqualTo(GetUp));
    }

    /// <summary>An answer that only calms leaves nothing to tell, so the turn found nothing new.</summary>
    [Test]
    public async Task AnAnswerThatOnlyCalms_FoundNothingNew()
    {
        await using var visit = new FollowRig();
        await TellAsync(visit, GetUp, getUp: true);
        var lines = visit.Lines.Count;
        visit.Show(FollowRig.AMan("reads", like: 1));
        visit.End(Finding.SomethingNew, "It's over. No need to get up.");
        await visit.LookAsync();

        Assert.That(visit.Lines, Has.Count.EqualTo(lines));
    }

    /// <summary>One that couldn't tell is still told as that, with its calming words cut.</summary>
    [Test]
    public async Task OneThatCouldntTell_StaysThat()
    {
        await using var visit = new FollowRig();
        await TellAsync(visit, GetUp, getUp: true);
        visit.Show(FollowRig.AMan("reads", like: 1));
        visit.End(Finding.CannotTell, "It is too dark to see his hands, but nothing to worry about.");
        var lines = visit.Lines.Count;
        visit.Rig.MoveAfterSeconds(3);
        await visit.Rig.UntilToldAsync(lines + 1);

        Assert.That(visit.Lines[^1], Is.EqualTo("It is too dark to see his hands."));
    }

    /// <summary>
    /// A sentence that can't be cut cleanly goes whole. The program tells the look's steps itself then, also one that
    /// it leaves to the AI at other times.
    /// </summary>
    [Test]
    public async Task ASentenceThatGoesWhole_IsMadeUpForByTheProgram()
    {
        await using var visit = new FollowRig();
        await TellAsync(visit, GetUp, getUp: true);
        await visit.SayNothingAsync(FollowRig.AMan(like: 1));
        var lines = visit.Lines.Count;
        visit.Show(FollowRig.AMan("walks to the gate", "standing", like: 1));
        visit.End(Finding.SomethingNew, "Nothing needs you while man 1 walks to the gate.");
        visit.Rig.MoveAfterSeconds(3);
        await visit.Rig.UntilToldAsync(lines + 1);

        Assert.That(string.Join(' ', visit.Lines.Skip(lines)),
            Does.Contain("walks to the gate").And.Not.Contain("Nothing needs you"));
        Assert.That(visit.Rig.Log.Lines.Select(line => line.Text), Has.Some.Contains("a whole sentence that calms"));
    }

    /// <summary>A new visit takes over what was open, until the set time has passed since the last look.</summary>
    [TestCase(59, null, true)]
    [TestCase(62, null, false)]
    [TestCase(62, 120, true)]
    public async Task ANewVisit_TakesItOver_WithinTheTimeThatIsSet(int minutesLater, int? within, bool isOpen)
    {
        var most = within is { } minutes
            ? WakeLimits.Default with { OpenTakenOverWithin = TimeSpan.FromMinutes(minutes) }
            : null;
        await using var visit = new FollowRig(most: most);
        await visit.SayAsync(FollowRig.AMan("", "standing", holds: "a bat", spot: "right"), GetUp);
        visit.Rig.Clock.Advance(TimeSpan.FromMinutes(minutesLater));
        await visit.SayNothingAsync(FollowRig.AMan());
        var looked = visit.Rig.Calls[^1].Looked!;

        Assert.Multiple(() =>
        {
            Assert.That(looked.Contains("Still open: the bat", StringComparison.Ordinal), Is.EqualTo(isOpen));
            Assert.That(looked.Contains(YouTold, StringComparison.Ordinal), Is.EqualTo(isOpen));
        });
    }

    /// <summary>The short lines end with where the thing was last, so quiet never sounds like the end.</summary>
    [Test]
    public async Task TheShortLines_SayWhereItWasLast()
    {
        var between = TimeSpan.FromSeconds(30);
        await using var visit = new FollowRig(most: WakeLimits.Default with { NextLookAfter = between });
        visit.Rig.Watch.Hear(SensorsNow.Notices);
        visit.Show(FollowRig.AMan("", "standing", holds: "a bat", spot: "right"));
        await visit.LookAsync("the program told what happened");
        visit.Show(FollowRig.AMan("", "standing", like: 1, holds: "a bat", spot: "right"));
        await visit.Rig.UntilAsync(() => visit.Rig.Clock.CountSet(between) >= 1, "The wait after the first look");
        visit.Rig.Clock.Advance(between);
        await visit.Rig.UntilAsync(() => visit.Rig.Signs.Count >= 1, "The line of the second look");

        Assert.That(visit.Rig.Signs[0].Kind, Is.EqualTo(SignKind.StillLooking));
        Assert.That(visit.Rig.Signs[0].StillOpen,
            Does.Match(@"^The bat was last seen at \d\d:\d\d, on the right\.$"));
    }

    private static async Task TellAsync(FollowRig visit, string words, bool getUp)
    {
        visit.Show(FollowRig.AMan());
        visit.Rig.Model = (_, stop) =>
        {
            visit.Rig.Turn.TryConclude(Finding.SomethingNew, words, getUp, stop);
            return Task.CompletedTask;
        };
        await visit.LookAsync("it told the person");
    }
}
