using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.Asking;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Lines;

/// <summary>
/// A movement nobody could look at since the Eye didn't answer keeps its look. It comes once the Eye is back, with no
/// new movement, and what it shows is told as what was there then.
/// </summary>
public sealed class MissedLookTests
{
    private static readonly HealthRead Silent = HealthRead.Unread(new TimeoutException());
    private static readonly PresenceAnswer Yes = new(MotionSensor: true, Radar: true);
    private static readonly PresenceAnswer No = new(MotionSensor: false, Radar: false);

    /// <summary>
    /// The line goes just after a movement and is back before the sensors notice anybody: seconds later the look comes,
    /// at once, for that movement.
    /// </summary>
    [Test]
    public async Task ALineThatWasGoneForSeconds_CostsNoLook()
    {
        await using var rig = new AwakeRig();
        var sensors = Listen(rig);
        var movedAt = await LoseTheEyeAsync(rig, sensors);

        rig.ReadHealth = () => Task.FromResult(rig.Health);
        rig.Clock.Advance(WakeLimits.BetweenFailures);
        Answer(rig, sensors, No);
        await rig.UntilAsync(() => rig.Calls.Count == 1, "The look, at the first answer and with nothing new noticed");
        await rig.UntilToldAsync(3);

        Assert.Multiple(() =>
        {
            Assert.That(rig.Calls[0].Moved.Select(moved => moved.At), Is.EqualTo(new[] { movedAt }));
            Assert.That(rig.Told.Select(news => (news.Why, news.TriesAgain, news.MissedAt)), Is.EqualTo(new[]
            {
                (NoLook.EyeAway, true, null), (NoLook.SeesAgain, false, null),
                ((NoLook?)null, false, (DateTimeOffset?)null)
            }));
            Assert.That(rig.Told.Skip(1).Select(news => news.At), Is.All.EqualTo(rig.Clock.GetUtcNow()),
                "the look's time where the photo has none, never the movement's");
        });
    }

    /// <summary>
    /// After an hour it says once that it can't, looks once when the Eye is back, and tells when the movement was and
    /// that nobody was in the photo by then. It didn't ask the Eye more than about once a minute.
    /// </summary>
    [Test]
    public async Task AfterAnHour_ItLooksOnce_AndSaysWhenTheMovementWas()
    {
        await using var rig = new AwakeRig();
        rig.FindNothingNew(PeopleSeen.None);
        var sensors = Listen(rig);
        var movedAt = await LoseTheEyeAsync(rig, sensors);
        var asked = 0;
        rig.ReadHealth = () =>
        {
            Interlocked.Increment(ref asked);
            return Task.FromResult(Silent);
        };
        for (var minute = 1; minute <= 60; minute++)
        {
            var waits = minute;
            await rig.UntilAsync(() => rig.Clock.CountSet(TimeSpan.FromMinutes(1)) >= waits, $"Wait {minute}");
            rig.Clock.Advance(TimeSpan.FromMinutes(1));
            Answer(rig, sensors, PresenceAnswer.Nothing);
            await rig.UntilAsync(() => asked >= waits, $"The try of minute {minute}");
        }

        rig.ReadHealth = () => Task.FromResult(rig.Health);
        await rig.UntilAsync(() => rig.Clock.CountSet(TimeSpan.FromMinutes(1)) >= 61, "The last try's end");
        rig.Clock.Advance(WakeLimits.BetweenFailures);
        Answer(rig, sensors, No);
        await rig.UntilToldAsync(3);
        rig.Clock.Advance(TimeSpan.FromMinutes(5));
        rig.Move();
        await rig.UntilWokenAsync(2);

        Assert.Multiple(() =>
        {
            Assert.That(asked, Is.LessThanOrEqualTo(65));
            Assert.That(rig.Told.Select(news => (news.Why, news.MissedAt)), Is.EqualTo(new[]
            {
                (NoLook.EyeAway, null), (NoLook.SeesAgain, movedAt),
                ((NoLook?)NoLook.NobodyByThen, (DateTimeOffset?)null)
            }));
            Assert.That(rig.Calls, Has.Count.EqualTo(2), "one look for it, and one for the next movement");
        });
    }

    /// <summary>
    /// A photo that breaks off is asked for again after the rest, with the sensors quiet too. One that never comes is
    /// given up after three tries, since each wakes the model.
    /// </summary>
    [TestCase(false, 2)]
    [TestCase(true, 4)]
    public async Task APhotoThatBreaksOff_IsTriedAgain(bool alwaysBreaks, int turns)
    {
        await using var rig = new AwakeRig();
        rig.Model = (_, _) =>
        {
            if (rig.Calls.Count > 1 && !alwaysBreaks) return rig.SayAsync("A man sits at the desk.");
            rig.Turn.NoteTrouble(NoLook.NoPhoto, eyeSaid: null, CancellationToken.None);
            return Task.CompletedTask;
        };
        rig.Move();
        for (var turn = 1; turn < turns; turn++)
        {
            await rig.UntilWokenAsync(turn);
            await rig.UntilAsync(() =>
            {
                if (rig.Calls.Count > turn) return true;
                rig.Clock.Advance(TimeSpan.FromSeconds(1));
                return false;
            }, $"Try {turn + 1}");
        }

        await rig.UntilWokenAsync(turns);
        for (var second = 0; second < 30; second++)
        {
            rig.Clock.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(TimeSpan.FromMilliseconds(5));
        }

        Assert.Multiple(() =>
        {
            Assert.That(rig.Calls, Has.Count.EqualTo(turns));
            Assert.That((rig.Told[0].Why, rig.Told[0].TriesAgain), Is.EqualTo(((NoLook?)NoLook.NoPhoto, true)));
            Assert.That(rig.Told.Any(news => news.Why == NoLook.SeesAgain), Is.EqualTo(!alwaysBreaks));
        });
    }

    /// <summary>Whoever asks for quiet wants no look afterwards at what moved before it.</summary>
    [Test]
    public async Task InQuiet_TheMissedLookIsDropped()
    {
        await using var rig = new AwakeRig();
        var sensors = Listen(rig);
        await LoseTheEyeAsync(rig, sensors);

        rig.Watch.SetQuiet(true);
        rig.ReadHealth = () => Task.FromResult(rig.Health);
        Answer(rig, sensors, No);
        rig.Watch.SetQuiet(false);
        rig.Clock.Advance(TimeSpan.FromMinutes(2));
        rig.Move();
        await rig.UntilWokenAsync(1);

        Assert.That(rig.Calls.Single().Moved, Has.Count.EqualTo(1));
        Assert.That(rig.Told.Select(news => news.MissedAt), Is.All.Null);
    }

    /// <summary>The listening's own reading of the answers, which has heard both sensors say no.</summary>
    private static NoticeWatch Listen(AwakeRig rig)
    {
        var sensors = new NoticeWatch(ListeningLimits.Default, rig.Clock, AwakeRig.Both);
        Answer(rig, sensors, No);
        return sensors;
    }

    /// <summary>
    /// Something moves and then nothing of the Eye answers any more. The read of its health hangs until the sensors
    /// count as silent, as it did on the real Eye.
    /// </summary>
    /// <returns>When it moved.</returns>
    private static async Task<DateTimeOffset> LoseTheEyeAsync(AwakeRig rig, NoticeWatch sensors)
    {
        var hangs = new TaskCompletionSource<HealthRead>(TaskCreationOptions.RunContinuationsAsynchronously);
        var isAsked = new TaskCompletionSource();
        rig.ReadHealth = () =>
        {
            isAsked.TrySetResult();
            return hangs.Task;
        };
        rig.Clock.Advance(TimeSpan.FromSeconds(1));
        var movedAt = rig.Clock.GetUtcNow();
        Answer(rig, sensors, Yes);
        await isAsked.Task.WaitAsync(TimeSpan.FromSeconds(20));
        for (var second = 0; second < 6; second++)
        {
            rig.Clock.Advance(TimeSpan.FromSeconds(1));
            Answer(rig, sensors, PresenceAnswer.Nothing);
        }

        rig.ReadHealth = () => Task.FromResult(Silent);
        hangs.SetResult(Silent);
        await rig.UntilToldAsync(1);
        return movedAt;
    }

    /// <summary>Hands on what one answer of the sensors is worth, as the listening does.</summary>
    private static void Answer(AwakeRig rig, NoticeWatch sensors, PresenceAnswer answer)
    {
        foreach (var notice in sensors.Take(answer)) rig.Watch.Hear(notice);
        rig.Watch.Hear(sensors.SensorsNow);
    }
}
