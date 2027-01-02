using Nagwag.Devices.Contract.Health;
using Nagwag.Packs.Watch.Movements;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.Asking;
using Nagwag.Packs.Watch.Noticing.Logging;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;

namespace Nagwag.Packs.Watch.Tests.Movements;

/// <summary>
/// The listening and the photos by themselves as one: neither ends the other, but for another Eye, which ends both.
/// </summary>
public sealed class EventListeningTests
{
    /// <summary>The program's limits, made short enough for a test.</summary>
    private static readonly ListeningLimits Short = new(
        Every: TimeSpan.FromMilliseconds(20),
        Patience: TimeSpan.FromMilliseconds(50),
        Silence: TimeSpan.FromSeconds(30),
        Gap: TimeSpan.FromSeconds(30),
        RadarQuiet: TimeSpan.FromSeconds(10),
        Together: TimeSpan.FromSeconds(3));

    /// <summary>
    /// Another Eye ends the listening as well, since what it notices isn't this chat's. The end of the chat comes after
    /// that as ever, and what was asked over is closed once.
    /// </summary>
    [Test]
    public async Task AnotherEye_EndsTheListening_Once()
    {
        await using var rig = new EventPhotosRig();
        rig.Health = () => Task.FromResult(EventPhotosRig.HealthWith([DevicePart.CameraModule]));
        var (asks, closed, over) = (0, 0, 0);
        var listening = new EventListening(LoggedListening.Start(_ =>
        {
            Interlocked.Increment(ref asks);
            return Task.FromResult(new PresenceAnswer(MotionSensor: true, Radar: true));
        }, () =>
        {
            Interlocked.Increment(ref closed);
            return ValueTask.CompletedTask;
        }, new KeptLog<LoggedListening>(), Short, rig.Photos.Hear), rig.Photos, () => { }, whenOver: () => over++);

        await rig.UntilAsync(() => Volatile.Read(ref closed) == 1, "The end of the listening");
        var asked = Volatile.Read(ref asks);
        await Task.Delay(TimeSpan.FromMilliseconds(200));

        Assert.That(Volatile.Read(ref asks), Is.EqualTo(asked), "nobody asks any more");
        Assert.That(over, Is.Zero, "the chat goes on");
        Assert.That(async () => await listening.DisposeAsync(), Throws.Nothing);
        Assert.That(over, Is.EqualTo(1), "what is left was written down");
        Assert.That(Volatile.Read(ref closed), Is.EqualTo(1));
    }

    /// <summary>
    /// A log that can't take a movement's line, as on a full disk, costs that line. The photo opens all the same, and
    /// the listening goes on.
    /// </summary>
    [Test]
    public async Task ALogThatTakesNoLine_CostsNoPhoto()
    {
        await using var rig = new EventPhotosRig();
        rig.OpenAnEvent();
        var asks = 0;
        await using var listening = LoggedListening.Start(_ =>
        {
            Interlocked.Increment(ref asks);
            return Task.FromResult(new PresenceAnswer(MotionSensor: true, Radar: true));
        }, () => ValueTask.CompletedTask, new FullLog(), Short, rig.Photos.Hear);

        await rig.UntilUsedAsync(1);
        var asked = Volatile.Read(ref asks);
        await rig.UntilAsync(() => Volatile.Read(ref asks) > asked + 3, "More asks after it");

        Assert.That(rig.Uses.Single().End, Is.EqualTo(PhotoEnd.Opened));
    }
}
