using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;

namespace Nagwag.Bench.Cli.Tests.Telling;

/// <summary>
/// The way from news to the screen: each line once, what waits as one text, and no fault, blocked screen or broken loop
/// that anybody else has to wait for.
/// </summary>
public sealed class ToldLinesTests
{
    private const string FirstRadar = "18:00:00 The radar noticed something.";

    private const string AnotherEyeSaid = "Another Eye answers now, so I've stopped listening. " +
                                          "Start the program again, and it says which Eye you have.";

    /// <summary>What was only counted comes when its ten minutes are over, with no news to bring it.</summary>
    [Test]
    public async Task TimeAlone_BringsTheMessage()
    {
        await using var rig = new ToldLinesRig();
        rig.Tell(RadarNoticed);
        await rig.UntilSaidAsync(FirstRadar);
        rig.Pass(5);
        rig.Tell(RadarNoticed);
        // Its turn has to come before the clock moves on.
        rig.Tell(EyeLost);
        await rig.UntilSaidAsync(FirstRadar, "I can't hear the Eye since 18:00:05, so I may miss something.");

        rig.Pass(600);

        await rig.UntilSaidAsync(FirstRadar, "I can't hear the Eye since 18:00:05, so I may miss something.",
            "18:10:05 The radar noticed something at 18:00:05.");
    }

    /// <summary>
    /// The listening and a look each find out that the Eye is away, and the person reads of it once, whoever is first.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task AnEyeThatIsAway_IsToldOnce(bool isHeardFirst)
    {
        await using var rig = new ToldLinesRig();
        var away = new AwakeNews(rig.Clock.GetUtcNow(), Said: null, NoLook.EyeAway);
        if (isHeardFirst) rig.Tell(EyeLost);
        rig.Told.Say("I can't reach the Eye.", offer: null, away);
        if (!isHeardFirst) rig.Tell(EyeLost);
        rig.Told.SayBeside("After it.");

        const string lost = "I can't hear the Eye since 18:00:00, so I may miss something.";
        await rig.UntilSaidAsync(isHeardFirst ? lost : "I can't reach the Eye.", "After it.");

        // Heard again and away once more is something new.
        rig.Pass(60);
        rig.Tell(EyeHeard);
        rig.Told.Say("I can't reach the Eye.", offer: null, away);
        await rig.UntilSaidAsync(isHeardFirst ? lost : "I can't reach the Eye.", "After it.",
            "I hear the Eye again.", "I can't reach the Eye.");
    }

    /// <summary>Five minutes of movement at an open question are one text with one number.</summary>
    [Test]
    public async Task AfterALongQuestion_OneLineComes()
    {
        await using var rig = new ToldLinesRig();
        rig.Screen.Hold();
        rig.Tell(RadarNoticed);
        await rig.UntilSaidAsync(FirstRadar);
        for (int count = 2; count <= 15; count++)
        {
            rig.Pass(21);
            rig.Tell(RadarNoticed);
            string at = rig.Clock.GetUtcNow().ToString("HH:mm:ss");
            await rig.UntilSaidAsync($"{at} The radar noticed something {count} times from 18:00:00 to {at}.");
        }

        rig.Screen.LetThrough();
        rig.Pass(60);
        rig.Tell(EyeLost);

        await rig.UntilSaidAsync("18:04:54 The radar noticed something 15 times from 18:00:00 to 18:04:54.",
            "I can't hear the Eye since 18:05:54, so I may miss something.");
    }

    /// <summary>The person reads the text just as we look, so the new one holds only what is new to them.</summary>
    [Test]
    public async Task ATextShownJustThen_IsNotSaidAgain()
    {
        await using var rig = new ToldLinesRig();
        rig.Screen.Hold();
        rig.Tell(RadarNoticed);
        await rig.UntilSaidAsync(FirstRadar);
        rig.Screen.AfterTheLook = rig.Screen.LetThrough;

        rig.Pass(1);
        rig.Tell(EyeLost);

        await rig.UntilSaidAsync(FirstRadar,
            "18:00:01 I lost the Eye at 18:00:01. Right now I can't hear it, so I may miss something.");
    }

    /// <summary>The photo of the only movement that waits takes its place, and tells it.</summary>
    [Test]
    public async Task APhotoOfWhatWaits_TellsIt()
    {
        await using var rig = new ToldLinesRig();
        rig.Screen.Hold();
        var walk = rig.Tell(BothNoticed);
        await rig.UntilSaidAsync("18:00:00 The motion sensor and the radar noticed something.");

        rig.Pass(4);
        rig.Tell(PhotoOpened, walk);

        await rig.UntilSaidAsync("18:00:04 Used for 18:00:00: the camera, 1 photo, opened.");
    }

    /// <summary>
    /// A line that can't be put in words is lost, and the next one comes. The log gets the kind of fault and no more.
    /// </summary>
    [Test]
    public async Task ASentenceThatFails_CostsThatLineAlone()
    {
        await using var rig = new ToldLinesRig();
        rig.Told.Tell(new(PhotoOpened, rig.Clock.GetUtcNow()));
        rig.Tell(EyeLost);

        await rig.UntilSaidAsync("I can't hear the Eye since 18:00:00, so I may miss something.");
        await rig.UntilLoggedAsync(1);
        Assert.That(rig.Log, Is.EqualTo((string[])
        [
            "Information: A line of the chat's own was lost to a fault of ours (InvalidOperationException). " +
            "The lines go on."
        ]));
    }

    /// <summary>
    /// The log says how long after the line before each line came, one that only passes by included, so a long silence
    /// can be found afterwards.
    /// </summary>
    [Test]
    public async Task EachLine_IsLoggedWithTheTimeSinceTheOneBefore()
    {
        await using var rig = new ToldLinesRig();
        rig.Told.Say("first", offer: null);
        await rig.UntilSaidAsync("first");
        rig.Pass(40);
        rig.Told.SayPassing("second");

        await rig.UntilSaidAsync("first", "second");
        await rig.UntilLoggedAsync(1);
        Assert.That(rig.Log.Single(), Is.EqualTo("Information: A line for the person, 40000 ms after the one before."));
    }

    /// <summary>A screen that breaks once costs that line, and its own words stay out of the log.</summary>
    [Test]
    public async Task AScreenThatBreaks_CostsThatLineAlone()
    {
        await using var rig = new ToldLinesRig();
        rig.Screen.OnShow = text =>
        {
            if (text == FirstRadar) throw new IOException("secret");
        };
        rig.Tell(RadarNoticed);
        rig.Tell(EyeLost);

        await rig.UntilSaidAsync("I can't hear the Eye since 18:00:00, so I may miss something.");
        await rig.UntilLoggedAsync(1);
        Assert.That(rig.Log.Single(), Does.Contain("IOException").And.Not.Contains("secret"));
    }

    /// <summary>
    /// A screen that takes nothing, as while a person selects text in it, holds up neither who has news, nor a typed
    /// word, nor the end. Once it takes lines again, all of it comes.
    /// </summary>
    [Test]
    public async Task AScreenThatBlocks_HoldsUpNobody()
    {
        await using var rig = new ToldLinesRig();
        rig.Screen.Block();
        rig.Tell(RadarNoticed);

        var began = TimeProvider.System.GetTimestamp();
        for (int i = 0; i < 1000; i++) rig.Tell(MotionNoticed);
        rig.Pass(30);
        Assert.That(TimeProvider.System.GetElapsedTime(began), Is.LessThan(TimeSpan.FromSeconds(1)));

        rig.Told.Quiet();
        rig.Told.SayAnotherEye();
        Assert.That(TimeProvider.System.GetElapsedTime(began), Is.LessThan(TimeSpan.FromSeconds(4)));

        rig.Screen.Unblock();
        await rig.UntilSaidAsync(FirstRadar, "18:00:00 The motion sensor noticed something.",
            "Quiet now: until you type listen, no lines and no photos by themselves. " +
            "I'll still tell you if I can't hear the Eye.",
            AnotherEyeSaid);
    }

    /// <summary>A screen that never takes a line again doesn't keep the chat from ending.</summary>
    [Test]
    public async Task AScreenThatHangsForEver_DoesntHoldTheEnd()
    {
        await using var rig = new ToldLinesRig();
        rig.Screen.Block();
        rig.Tell(RadarNoticed);

        var end = rig.Told.DisposeAsync().AsTask();

        Assert.That(await Task.WhenAny(end, Task.Delay(TimeSpan.FromSeconds(3))), Is.SameAs(end));
    }

    /// <summary>
    /// Should the loop itself ever end, the person is told at once, a typed word still gets that answer, and nothing
    /// waits for the loop.
    /// </summary>
    [Test]
    public async Task ItsOwnEnd_IsSaid_AndNothingHangs()
    {
        const string ended = "18:00:00 I've stopped listening because of a fault of my own, so I notice nothing " +
                             "more. Close this chat and open it again.";
        await using var rig = new ToldLinesRig(clock: new BrokenClock(ToldLinesRig.Began));
        await rig.UntilSaidAsync(ended);
        await rig.UntilLoggedAsync(1);
        Assert.That(rig.Log.Single(), Does.Contain("NotSupportedException"));

        rig.Tell(RadarNoticed);
        rig.Pass(7);
        rig.Told.Quiet();
        rig.Told.Listen();

        await rig.UntilSaidAsync(ended, ended, ended);
    }

    /// <summary>
    /// Photos that failed while the chat showed nothing are counted in one text, under what was noticed each time.
    /// </summary>
    [Test]
    public async Task PhotosThatFailedWhileItWaited_AreCountedInOneText()
    {
        await using var rig = new ToldLinesRig();
        rig.Screen.Hold();
        rig.Tell(PhotoMissing, rig.Tell(BothNoticed));
        await rig.UntilDrawnAsync("""

                                  ! 18:00:00  Photos that didn't open since 18:00:00: 1.
                                    The motion sensor and the radar noticed something at 18:00:00.

                                  """);
        rig.Pass(32);
        rig.Tell(PhotoMissing, rig.Tell(BothNoticed));

        await rig.UntilDrawnAsync("""

                                  ! 18:00:32  Photos that didn't open since 18:00:00: 2.
                                    The motion sensor and the radar noticed something 2 times from 18:00:00 to
                                    18:00:32.

                                  """);
    }

    /// <summary>What waited is told before another Eye is, and nothing at all after it.</summary>
    [Test]
    public async Task AnotherEye_ComesAfterWhatWaited_AndIsTheLast()
    {
        await using var rig = new ToldLinesRig();
        rig.Tell(RadarNoticed);
        rig.Tell(RadarNoticed);

        rig.Told.SayAnotherEye();
        rig.Tell(EyeLost);
        rig.Told.Quiet();

        await rig.UntilSaidAsync(FirstRadar, "18:00:00 The radar noticed something at 18:00:00.",
            AnotherEyeSaid,
            "This chat is over. What you just typed was not run.");
    }

    /// <summary>A clock that can't make a timer, which is how the loop breaks as it begins.</summary>
    private sealed class BrokenClock(DateTimeOffset began) : FakeTimeProvider(began)
    {
        /// <inheritdoc />
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime,
            TimeSpan period) => throw new NotSupportedException();
    }
}
