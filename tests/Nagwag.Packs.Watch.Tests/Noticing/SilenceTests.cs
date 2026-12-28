using System.Text.Json;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Tests.Noticing;

/// <summary>What is told when no reading comes, and that nothing which goes wrong ends the listening.</summary>
[TestFixture]
public sealed class SilenceTests
{
    /// <summary>The sensors' last reading and the Eye's last answer can be different.</summary>
    private static Notice.CantHear Away(double read, double answered) =>
        new(ListeningRig.At(read), ListeningRig.Both) { EyeSilentSince = ListeningRig.At(answered) };

    /// <summary>Up to five seconds may be nothing at all, such as a photo being taken.</summary>
    [Test]
    public async Task SilenceOf4Point9Seconds_SaysNothing()
    {
        await using var rig = new ListeningRig(now => now is 0 ? Reply.No : Reply.Nothing);

        rig.Pass(4.9);

        // The asks went on, so it was listening and had nothing to tell.
        Assert.That(rig.Asked, Has.Count.EqualTo(5));
        Assert.That(rig.Told, Is.Empty);
    }

    /// <summary>The time told is when it was last heard, and one silence is told once, however long it lasts.</summary>
    [Test]
    public async Task SilenceOf5Seconds_SaysCantHear_Once()
    {
        await using var rig = new ListeningRig(now => now is 0 ? Reply.No : Reply.Nothing);
        Notice[] once = [Away(0, 0)];

        rig.Pass(5);
        Assert.That(rig.Told, Is.EqualTo(once));

        rig.Pass(600);
        Assert.That(rig.Told, Is.EqualTo(once));
    }

    /// <summary>The five seconds can end in the middle of an ask that hangs, and it is told then, not later.</summary>
    [Test]
    public async Task SilenceThatEndsDuringAnAsk_IsToldThen()
    {
        await using var rig = new ListeningRig(now => now is 0 ? Reply.No.Late(0.3) : Reply.Held);

        rig.Pass(5.2);
        Assert.That(rig.Told, Is.Empty);

        rig.Pass(0.1);
        Assert.That(rig.Told, Is.EqualTo(new[] { Away(0.3, 0.3) }));
    }

    /// <summary>An Eye that never answers at all is told as well, counted from the start.</summary>
    [Test]
    public async Task AnEyeThatNeverAnswered_IsToldFromTheStart()
    {
        await using var rig = new ListeningRig(_ => Reply.Nothing);

        rig.Pass(5);

        Assert.That(rig.Told, Is.EqualTo(new[] { Away(0, 0) }));
    }

    /// <summary>One ask that hangs costs two seconds, and the next one starts then, never beside it.</summary>
    [Test]
    public async Task AnAnswerThatNeverComes_IsGivenUpAt2Seconds()
    {
        await using var rig = new ListeningRig(_ => Reply.Held);

        rig.Pass(4);

        Assert.That(rig.Asked, Is.EqualTo(new double[] { 0, 2, 4 }));
        Assert.That(rig.MostOpen, Is.EqualTo(1));
    }

    /// <summary>
    /// An ask that was given up may need a moment to end, and the next one waits for that. One that won't end at all
    /// gets two seconds more, since the listening must go on.
    /// </summary>
    [TestCase(0.5, new[] { 0, 2.5, 5 }, 1)]
    [TestCase(3, new[] { 0, 4.0, 8 }, 2)]
    public async Task AnAskThatIsSlowToLetGo_IsWaitedFor(double letsGoAfter, double[] asked, int mostOpen)
    {
        var slow = Reply.Held with { LetsGoAfter = TimeSpan.FromSeconds(letsGoAfter) };
        await using var rig = new ListeningRig(_ => slow);

        rig.Pass(asked[^1]);

        Assert.That(rig.Asked, Is.EqualTo(asked));
        Assert.That(rig.MostOpen, Is.EqualTo(mostOpen));
    }

    /// <summary>
    /// A photo keeps the Eye busy for a while: one ask is given up, and the next has a late answer. That is a gap, and
    /// no reason to say that nothing is heard.
    /// </summary>
    [Test]
    public async Task APhotoInBetween_IsNoSilence()
    {
        await using var rig = new ListeningRig(now => now switch
        {
            1 => Reply.Held,
            3 => Reply.No.Late(1.5),
            _ => Reply.No
        });

        rig.Pass(10);

        Notice[] gap = [new Notice.Gap(ListeningRig.At(0), ListeningRig.At(4.5), ListeningRig.Both)];
        Assert.That(rig.Told, Is.EqualTo(gap));
    }

    /// <summary>An Eye that refuses can be heard, so it is never told as silence, but it is a gap.</summary>
    [Test]
    public async Task ARefusalInOneOfItsStates_IsNotSilence()
    {
        await using var rig = new ListeningRig(now => now is >= 1 and <= 6 ? Reply.Refused : Reply.No);

        rig.Pass(6.9);
        Assert.That(rig.Asked, Has.Count.EqualTo(8));
        Assert.That(rig.Told, Is.Empty);

        rig.Pass(0.1);
        Notice[] gap = [new Notice.Gap(ListeningRig.At(0), ListeningRig.At(7), ListeningRig.Both)];
        Assert.That(rig.Told, Is.EqualTo(gap));
    }

    /// <summary>
    /// The silence begins once the refusals end, but the time told is that of the last reading, since nothing was known
    /// of the sensors in between.
    /// </summary>
    [Test]
    public async Task CantHear_AfterRefusals_NamesTheLastReading()
    {
        await using var rig = new ListeningRig(now => now switch
        {
            0 => Reply.No,
            <= 6 => Reply.Refused,
            _ => Reply.Nothing
        });

        rig.Pass(10.9);
        Assert.That(rig.Told, Is.Empty);

        rig.Pass(0.1);
        Assert.That(rig.Told, Is.EqualTo(new[] { Away(0, 6) }));
    }

    /// <summary>A refusal says nothing of the sensors, so it doesn't end a silence that was told.</summary>
    [Test]
    public async Task ARefusalAfterCantHear_IsNotHearingAgain()
    {
        await using var rig = new ListeningRig(now => now switch
        {
            0 => Reply.No,
            8 => Reply.Refused,
            _ => Reply.Nothing
        });

        rig.Pass(12.9);
        var answer = new Notice.AnswersAgain(ListeningRig.At(8), ListeningRig.Both);
        Assert.That(rig.Told, Is.EqualTo(new Notice[] { Away(0, 0), answer }));

        rig.Pass(0.1);
        Notice[] told = [Away(0, 0), answer, Away(0, 8)];
        Assert.That(rig.Told, Is.EqualTo(told));
        rig.Pass(7);
        Assert.That(rig.Told, Is.EqualTo(told));
    }

    /// <summary>A stretch without a reading is told once it is over two seconds, with both its ends.</summary>
    [Test]
    public async Task AGapOver2Seconds_IsKept_AndOneUnderIsNot()
    {
        await using var shorter = new ListeningRig(now => now is 1 ? Reply.No.Late(0.9) : Reply.No);
        await using var longer = new ListeningRig(now => now switch
        {
            1 => Reply.Nothing,
            2 => Reply.No.Late(0.1),
            _ => Reply.No
        });

        shorter.Pass(5);
        longer.Pass(5);

        Assert.That(shorter.Asked, Has.Count.GreaterThan(4));
        Assert.That(shorter.Told, Is.Empty);
        Notice[] gap = [new Notice.Gap(ListeningRig.At(0), ListeningRig.At(2.1), ListeningRig.Both)];
        Assert.That(longer.Told, Is.EqualTo(gap));
    }

    /// <summary>The Eye is away for a minute, comes back, and then something moves.</summary>
    [Test]
    public async Task AnEyeThatComesBack_IsSaidOnce_AndIsHeardAgain()
    {
        await using var rig = new ListeningRig(now => now switch
        {
            0 => Reply.No,
            < 60 => Reply.Nothing,
            65 => Reply.Yes,
            _ => Reply.No
        });

        rig.Pass(70);

        Notice[] all =
        [
            Away(0, 0),
            new Notice.AnswersAgain(ListeningRig.At(60), ListeningRig.Both),
            new Notice.Gap(ListeningRig.At(0), ListeningRig.At(60), ListeningRig.Both),
            new Notice.HeardAgain(ListeningRig.At(60), ListeningRig.Both),
            new Notice.Movement(ListeningRig.At(65), NoticingSensors.MotionSensor)
        ];
        Assert.That(rig.Told, Is.EqualTo(all));
    }

    /// <summary>Whatever an ask throws, the next one is asked and a movement is noticed.</summary>
    [TestCase(typeof(HttpRequestException))]
    [TestCase(typeof(JsonException))]
    [TestCase(typeof(OperationCanceledException))]
    [TestCase(typeof(InvalidOperationException))]
    public async Task AnythingThrown_NeverEndsTheListening(Type kind)
    {
        await using var rig = new ListeningRig(now => now switch
        {
            1 => throw (Exception)Activator.CreateInstance(kind)!,
            2 => Reply.Yes,
            _ => Reply.No
        });

        rig.Pass(4);

        Notice[] one = [new Notice.Movement(ListeningRig.At(2), NoticingSensors.MotionSensor)];
        Assert.That(rig.Told, Is.EqualTo(one));
    }

    /// <summary>
    /// A notice that can't be told, such as to a log that fails, is lost alone: the next one of the same answer is
    /// told, the asking goes on, and a later movement is told as usual.
    /// </summary>
    [TestCase(typeof(IOException))]
    [TestCase(typeof(ObjectDisposedException))]
    [TestCase(typeof(OperationCanceledException))]
    public async Task ATellThatThrows_NeverEndsTheListening(Type kind)
    {
        await using var rig = new ListeningRig(now => now switch
        {
            1 or 2 => Reply.Nothing,
            3 or 6 => Reply.Yes,
            _ => Reply.No
        });
        rig.OnTold = notice =>
        {
            if (notice is Notice.Gap) throw (Exception)Activator.CreateInstance(kind, "The disk is full.")!;
        };

        rig.Pass(8);

        Notice[] all =
        [
            new Notice.Gap(ListeningRig.At(0), ListeningRig.At(3), ListeningRig.Both),
            new Notice.Movement(ListeningRig.At(3), NoticingSensors.MotionSensor),
            new Notice.Movement(ListeningRig.At(6), NoticingSensors.MotionSensor)
        ];
        Assert.Multiple(() =>
        {
            Assert.That(rig.Told, Is.EqualTo(all));
            Assert.That(rig.Asked, Has.Count.EqualTo(9));
            Assert.That(rig.Ended, Is.Empty);
        });
    }

    /// <summary>
    /// While a notice is told nothing is asked. A tell that takes long therefore leaves a gap, which is told as one,
    /// so the listening never stood still without a word.
    /// </summary>
    [Test]
    public async Task ATellThatTakesLong_IsToldAsAGap()
    {
        await using var rig = new ListeningRig(now => now is 1 ? Reply.Yes : Reply.No);
        rig.OnTold = notice =>
        {
            if (notice is Notice.Movement) rig.Clock.Advance(TimeSpan.FromSeconds(4));
        };

        rig.Pass(3);

        Notice[] all =
        [
            new Notice.Movement(ListeningRig.At(1), NoticingSensors.MotionSensor),
            new Notice.Gap(ListeningRig.At(1), ListeningRig.At(5), ListeningRig.Both)
        ];
        Assert.That(rig.Told, Is.EqualTo(all));
    }

    /// <summary>
    /// A fault of the listening's own ends it, which is told once with the fault. The chat's end comes as usual then,
    /// even when that couldn't be told either.
    /// </summary>
    [Test]
    public async Task AFaultOfItsOwn_IsTold_AndTheChatStillEnds([Values] bool canBeTold)
    {
        var rig = new ListeningRig(_ => Reply.No);
        rig.OnEnded = () =>
        {
            if (!canBeTold) throw new IOException("The disk is full.");
        };
        rig.Pass(2.5);

        rig.Clock.IsBroken = true;
        rig.Pass(1);
        rig.Clock.IsBroken = false;
        rig.Pass(10);

        Assert.That(rig.Ended.Select(fault => fault.GetType()),
            Is.EqualTo(new[] { typeof(InvalidOperationException) }));
        Assert.That(async () => await rig.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)),
            Throws.Nothing);
    }

    /// <summary>Once it is let go it asks nothing more, not even when that is in the middle of an ask.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task TheChatsEnd_EndsTheAsking(bool duringAnAsk)
    {
        var rig = new ListeningRig(now => duringAnAsk && now is 2 ? Reply.Held : Reply.No);
        rig.Pass(2.5);
        Assert.That(rig.Asked, Has.Count.EqualTo(3));

        await rig.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        rig.Pass(60);

        Assert.That(rig.Asked, Has.Count.EqualTo(3));
        Assert.That(rig.Told, Is.Empty);
    }

    /// <summary>A computer sets its clock right by itself now and then, and an hour's jump is no silence.</summary>
    [Test]
    public async Task ATimeOfDayThatJumps_IsNoSilenceAndNoGap()
    {
        await using var rig = new ListeningRig(now => now is 4 ? Reply.Yes : Reply.No);

        rig.Pass(2.5);
        rig.Clock.Jump(TimeSpan.FromHours(1));
        rig.Pass(2.5);

        Notice[] movement = [new Notice.Movement(ListeningRig.At(4).AddHours(1), NoticingSensors.MotionSensor)];
        Assert.That(rig.Told, Is.EqualTo(movement));
    }
}
