using Nagwag.Packs.Watch.Noticing;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;

namespace Nagwag.Bench.Cli.Tests.Telling;

/// <summary>What the chat answers when a person types quiet or listen, by how the Eye can be heard just then.</summary>
public sealed class TypedWordsTests
{
    private const string Quiet = "Quiet now: until you type listen, no lines and no photos by themselves. " +
                                 "I'll still tell you if I can't hear the Eye.";

    private const string Listening = "Listening again.";

    /// <summary>
    /// Both answers letter for letter, no line in between, and after listen the first one comes at once again.
    /// </summary>
    [Test]
    public async Task Quiet_StopsTheLines_AndListenStartsThem()
    {
        await using var rig = new ToldLinesRig();
        rig.Told.Quiet();
        rig.Tell(MotionNoticed);
        rig.Told.Quiet();
        rig.Told.Listen();
        rig.Tell(RadarNoticed);

        await rig.UntilSaidAsync(Quiet, Quiet, Listening, "18:00:00 The radar noticed something.");
    }

    /// <summary>At an open question the answer stands where the lines stood that it stopped.</summary>
    [Test]
    public async Task Quiet_WhileLinesWait_TakesTheirPlace()
    {
        await using var rig = new ToldLinesRig();
        rig.Screen.Hold();
        rig.Tell(RadarNoticed);
        rig.Told.Quiet();
        await rig.UntilSaidAsync(Quiet);

        rig.Told.Listen();
        rig.Tell(EyeLost);
        await rig.UntilSaidAsync(Quiet, Listening, "I can't hear the Eye since 18:00:00, so I may miss something.");
    }

    /// <summary>
    /// What nobody may miss comes under quiet too: the Eye lost and heard again, and neither sensor. One of two is
    /// told only at listen, and then once.
    /// </summary>
    [Test]
    public async Task Quiet_NeverHidesThatNothingIsHeard()
    {
        await using var rig = new ToldLinesRig();
        rig.Told.Quiet();
        rig.Tell(EyeLost);
        rig.Pass(1);
        rig.Tell(EyeHeard);
        rig.Tell(RadarLost);
        rig.Pass(1);
        rig.Tell(MotionLost);
        rig.Tell(RadarHeard);
        rig.Told.Listen();

        await rig.UntilSaidAsync(Quiet, "I can't hear the Eye since 18:00:00, so I may miss something.",
            "I hear the Eye again.",
            "I can't hear the motion sensor or the radar since 18:00:02, so I notice nothing now.",
            "I hear the radar again, so I can notice something again.\nI still can't hear the motion sensor.",
            Listening,
            "18:00:02 I can't hear the motion sensor since 18:00:02, so I may miss something. I still hear the radar.");
    }

    /// <summary>With the Eye away no sensor can be heard, so no line at listen says that one is.</summary>
    [Test]
    public async Task ListenWhileTheEyeIsAway_NeverSaysAnotherSensorIsHeard()
    {
        await using var rig = new ToldLinesRig();
        rig.Told.Quiet();
        rig.Tell(MotionLost);
        rig.Pass(5);
        rig.Tell(EyeLost);
        rig.Told.Listen();

        await rig.UntilSaidAsync(Quiet, "I can't hear the Eye since 18:00:05, so I may miss something.",
            $"{Listening}\nI still can't hear the Eye.",
            "I can't hear the motion sensor since 18:00:00, so I notice nothing now.");
    }

    /// <summary>Neither sensor, or an Eye's only one, is named the same way.</summary>
    [Test]
    public async Task Listen_NamesWhatStillCantBeHeard()
    {
        await using var both = new ToldLinesRig();
        both.Tell(MotionLost);
        both.Tell(RadarLost);
        both.Told.Listen();
        await WaitForAsync(both, $"{Listening}\nI still can't hear the motion sensor or the radar.");

        await using var only = new ToldLinesRig(NoticingSensors.Radar);
        only.Tell(OnlyRadarLost);
        only.Told.Listen();
        await WaitForAsync(only, $"{Listening}\nI still can't hear the radar.");
    }

    /// <summary>With no sensor there is nothing to be quiet about, and that is the answer to both.</summary>
    [Test]
    public async Task WithNoSensor_BothWordsSaySo()
    {
        await using var rig = new ToldLinesRig(NoticingSensors.None);
        rig.Told.Quiet();
        rig.Told.Listen();

        await rig.UntilSaidAsync("This Eye has no sensor I can listen to.", "This Eye has no sensor I can listen to.");
    }

    /// <summary>Once the listening broke, "listening again" would be untrue, so that sentence is the answer.</summary>
    [Test]
    public async Task AfterTheListeningEnded_BothWordsSayThatAgain_WithItsTime()
    {
        const string ended = "18:00:00 I've stopped listening because of a fault of my own, so I notice nothing " +
                             "more. Close this chat and open it again.";
        await using var rig = new ToldLinesRig();
        rig.Tell(ListeningEnded);
        rig.Pass(9);
        rig.Told.Quiet();
        rig.Told.Listen();

        await rig.UntilSaidAsync(ended, ended, ended);
    }

    /// <summary>What was typed while the Eye is away didn't run, and that is said word for word.</summary>
    [Test]
    public async Task AnEyeThatIsAway_IsSaid()
    {
        await using var rig = new ToldLinesRig();
        rig.Told.SayEyeIsAway();

        await rig.UntilSaidAsync("I can't hear the Eye right now, so what you typed didn't run, and a waiting " +
                                 "question counts as no. Try it again in a moment.");
    }

    /// <summary>The chat asks for a new line as soon as this returns, so the answer has to stand there.</summary>
    [Test]
    public async Task AnAnswerToATypedWord_StandsThereAsTheCallReturns()
    {
        const string answer = "There is no photo yet.";
        await using var rig = new ToldLinesRig();
        rig.Screen.OnShow = _ => Thread.Sleep(50);
        rig.Told.SayBeside(answer);
        rig.Told.WaitUntilSaid();

        Assert.That(rig.Screen.Texts, Is.EqualTo([answer]));
    }

    /// <summary>Waits until this is the last text on the screen.</summary>
    private static Task WaitForAsync(ToldLinesRig rig, string last) =>
        rig.UntilSaidAsync([.. rig.Screen.Texts.SkipLast(1), last]);
}
