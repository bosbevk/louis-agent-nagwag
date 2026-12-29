using Nagwag.Bench.Cli.Awake;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Telling;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;

namespace Nagwag.Bench.Cli.Tests.Telling.Absence;

/// <summary>
/// The listening and the watchman's looks each find out by themselves that the Eye is away. The person reads one line
/// when it goes and one when it is back, whoever finds out first.
/// </summary>
public sealed class OneAbsenceTests
{
    private const string Heard = "I can't reach the Eye. I'm trying again. Since 18:00:00 I may miss something.";
    private const string Looked = "18:00  I can't reach the Eye. I'm trying again.";
    private const string Lost = "18:00  The photo got lost on the way. I'm trying again.";
    private const string NoAnswer = "18:00  I couldn't reach the Eye, so I have no photo. I'm trying again.";
    private const string Back = "The Eye is back.";

    /// <summary>The listening is first, and the look and the photo that fail with it say nothing beside it.</summary>
    [Test]
    public async Task TheListeningFirst_IsOneLineAtEachEnd()
    {
        await using var rig = new ToldLinesRig();
        rig.Tell(EyeLost);
        Say(rig, NoLook.PhotoLost);
        Say(rig, NoLook.NoAnswer);
        Say(rig, NoLook.EyeAway);
        rig.Pass(50);
        rig.Tell(EyeHeard);
        Say(rig, NoLook.SeesAgain);
        rig.Told.Say("the look's own words", offer: null);

        await rig.UntilSaidAsync(Heard, Back, "the look's own words");
    }

    /// <summary>
    /// The look is first, and the listening finds the same silence five seconds later, counted from the Eye's last
    /// answer. A photo lost before anybody knew keeps its line.
    /// </summary>
    [TestCase(NoLook.EyeAway, new[] { Looked, Back })]
    [TestCase(NoLook.NoAnswer, new[] { NoAnswer, Back })]
    [TestCase(NoLook.PhotoLost, new[] { Lost, Heard, Back })]
    public async Task TheLookFirst_IsOneLineAtEachEnd(NoLook why, string[] said)
    {
        await using var rig = new ToldLinesRig();
        var answered = rig.Clock.GetUtcNow();
        rig.Pass(1);
        Say(rig, why);
        await rig.UntilSaidAsync(said[0]);
        rig.Pass(4);
        rig.Told.Tell(new News(EyeLost, answered));
        rig.Pass(20);
        rig.Tell(EyeHeard);
        Say(rig, NoLook.SeesAgain);
        rig.Told.Say("the look's own words", offer: null);

        await rig.UntilSaidAsync([.. said, "the look's own words"]);
    }

    /// <summary>Too short for the listening to notice, so the look that works again says the Eye is back.</summary>
    [Test]
    public async Task AShortAbsence_EndsInTheSameWords()
    {
        await using var rig = new ToldLinesRig();
        Say(rig, NoLook.EyeAway);
        Say(rig, NoLook.SeesAgain);
        Say(rig, NoLook.PhotoLost);
        Say(rig, NoLook.SeesAgain);

        await rig.UntilSaidAsync(Looked, $"18:00  {Back}", Lost, "18:00  I can see again.");
    }

    /// <summary>A movement missed a while ago is told of all the same, without that it sees again.</summary>
    [Test]
    public async Task AMovementMissedMeanwhile_IsStillTold()
    {
        await using var rig = new ToldLinesRig();
        rig.Tell(EyeLost);
        rig.Pass(120);
        rig.Tell(EyeHeard);
        Say(rig, NoLook.SeesAgain, missedAt: ToldLinesRig.Began);

        await rig.UntilSaidAsync(Heard, Back, "18:02  Something moved at 18:00, and I couldn't look then.");
    }

    /// <summary>The watchman's line of this, as the waking hands it in.</summary>
    private static void Say(ToldLinesRig rig, NoLook why, DateTimeOffset? missedAt = null)
    {
        var news = new AwakeNews(rig.Clock.GetUtcNow(), Said: null, why)
        {
            TriesAgain = why is not NoLook.SeesAgain,
            MissedAt = missedAt
        };
        rig.Told.Say(new AwakeWords(rig.Clock).Write(news), offer: null, news);
    }
}
