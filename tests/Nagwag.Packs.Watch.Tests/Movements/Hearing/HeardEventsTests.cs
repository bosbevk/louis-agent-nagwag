using System.Collections.Concurrent;
using Nagwag.Devices.Contract.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Movements.Hearing;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.Asking;
using Nagwag.Packs.Watch.Noticing.Logging;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;

namespace Nagwag.Packs.Watch.Tests.Movements.Hearing;

/// <summary>
/// The one place all that happens beside a chat goes through: everything in its order, one at a time, and whoever is
/// plugged in there can break without costing the listening, the photos or another hearer anything.
/// </summary>
public sealed class HeardEventsTests
{
    private const string FaultLine = "Something the Eye noticed was lost to the chat's lines by a fault of ours " +
                                     "(ArgumentOutOfRangeException).";

    /// <summary>The program's limits, made short enough for a test.</summary>
    private static readonly ListeningLimits Short = new(
        Every: TimeSpan.FromMilliseconds(20),
        Patience: TimeSpan.FromMilliseconds(50),
        Silence: TimeSpan.FromSeconds(30),
        Gap: TimeSpan.FromSeconds(30),
        RadarQuiet: TimeSpan.FromSeconds(10),
        Together: TimeSpan.FromSeconds(3));

    private static readonly Notice AMovement = new Notice.Movement(EventPhotosRig.Began, NoticingSensors.Radar);

    private static readonly PhotoUse AUse =
        new(EventPhotosRig.Began, PhotoEnd.Opened, 1, EventPhotosRig.Began);

    /// <summary>
    /// With a hearer that throws at every notice and every use of the camera, the asking goes on, the photo opens, both
    /// logs have their lines and the hearer after it hears both. The faults are in the log by their kind alone.
    /// </summary>
    [Test]
    public async Task WhoeverHears_MayThrow_AndNothingEnds()
    {
        var faults = new KeptLog<HeardEvents>();
        var after = new ConcurrentQueue<string>();
        var broken = new ScriptedHearer(_ => throw new ArgumentOutOfRangeException("secret"));
        var heard = new HeardEvents([broken, new ScriptedHearer(after.Enqueue)], faults);
        await using var rig = new EventPhotosRig(tell: heard.Hear);
        rig.OpenAnEvent();
        var log = new KeptLog<LoggedListening>();
        var asks = 0;
        await using var listening = LoggedListening.Start(_ =>
        {
            Interlocked.Increment(ref asks);
            return Task.FromResult(new PresenceAnswer(MotionSensor: true, Radar: true));
        }, () => ValueTask.CompletedTask, log, Short, notice =>
        {
            heard.Hear(notice);
            rig.Photos.Hear(notice);
        });

        await rig.UntilSaidAsync(1);
        var asked = Volatile.Read(ref asks);
        await rig.UntilAsync(() => Volatile.Read(ref asks) > asked + 3, "More asks after it");

        Assert.Multiple(() =>
        {
            Assert.That(after, Is.EqualTo(new[] { "notice", "photo" }));
            Assert.That(rig.Uses.Single().End, Is.EqualTo(PhotoEnd.Opened));
            Assert.That(rig.Log.Lines.Single().Text, Does.EndWith("opened."));
            Assert.That(log.Lines, Has.Count.EqualTo(1));
            Assert.That(faults.Lines.Select(line => line.Text), Is.EqualTo(new[] { FaultLine, FaultLine }));
        });
    }

    /// <summary>Each thing goes to every hearer in their order, before the next thing goes to any.</summary>
    [Test]
    public void EachThing_GoesToAll_InTheirOrder()
    {
        var said = new List<string>();
        var heard = new HeardEvents([new ScriptedHearer(what => said.Add($"first {what}")),
            new ScriptedHearer(what => said.Add($"second {what}"))], new KeptLog<HeardEvents>());

        heard.Hear(AMovement);
        heard.HearTheEnd();
        heard.HearAnotherEye();

        Assert.That(said, Is.EqualTo(new[]
        {
            "first notice", "second notice", "first end", "second end", "first another Eye", "second another Eye"
        }));
    }

    /// <summary>
    /// A fault of its own ends the listening: whoever hears is told before the log is, so a log that takes nothing
    /// keeps it from nobody.
    /// </summary>
    [Test]
    public async Task TheListeningsOwnEnd_IsHeard_BeforeTheLog()
    {
        var log = new KeptLog<LoggedListening>();
        var linesAtTheEnd = -1;
        var ended = new TaskCompletionSource();
        await using var listening = LoggedListening.Start(_ => Task.FromResult(PresenceAnswer.Nothing),
            () => ValueTask.CompletedTask, log, Short with { Every = TimeSpan.MaxValue }, _ => { }, hearEnd: () =>
            {
                linesAtTheEnd = log.Lines.Count;
                ended.SetResult();
            });

        await ended.Task.WaitAsync(TimeSpan.FromSeconds(20));
        await using var rig = new EventPhotosRig();
        await rig.UntilAsync(() => log.Lines.Count == 1, "The end's line in the log");

        Assert.That(linesAtTheEnd, Is.Zero);
    }

    /// <summary>Two threads never have a turn at once, so a hearer needs no lock of its own.</summary>
    [Test]
    public void EachHasItsTurnAlone()
    {
        var (inside, most) = (0, 0);
        var heard = new HeardEvents([new ScriptedHearer(_ =>
        {
            most = Math.Max(most, Interlocked.Increment(ref inside));
            Thread.SpinWait(50);
            Interlocked.Decrement(ref inside);
        })], new KeptLog<HeardEvents>());

        Parallel.For(0, 4000, turn =>
        {
            if (turn % 2 == 0) heard.Hear(AUse);
            else heard.Hear(AMovement);
        });

        Assert.That(most, Is.EqualTo(1));
    }

    /// <summary>Another Eye that a photo's look finds is heard, before the listening to it ends.</summary>
    [Test]
    public async Task AnotherEye_IsHeard()
    {
        await using var rig = new EventPhotosRig();
        rig.Health = () => Task.FromResult(EventPhotosRig.HealthWith([DevicePart.CameraModule]));
        var heard = new TaskCompletionSource();
        await using var listening = new EventListening(LoggedListening.Start(
            _ => Task.FromResult(new PresenceAnswer(MotionSensor: true, Radar: true)), () => ValueTask.CompletedTask,
            new KeptLog<LoggedListening>(), Short, rig.Photos.Hear), rig.Photos, heard.SetResult);

        Assert.That(async () => await heard.Task.WaitAsync(TimeSpan.FromSeconds(20)), Throws.Nothing);
    }
}
