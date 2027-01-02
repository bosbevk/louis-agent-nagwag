using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Testing.Clocks;

namespace Nagwag.Packs.Watch.Tests.Movements.Holding;

/// <summary>
/// An Eye drops the photo it takes as it wakes. So a movement's first ask waits a moment for an Eye that still says it
/// only watches, and is made anyway when that is over.
/// </summary>
public sealed class WakingEyeTests
{
    private static readonly TimeSpan LookAgain = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly HealthRead _watching = EventPhotosRig.Pretend;
    private readonly HealthRead _awake = EventPhotosRig.HealthWith(
        EventPhotosRig.Pretend.Health!.PretendParts, EventPhotosRig.AnEvent(), OperatingState.Detection);

    /// <summary>It is asked as soon as the Eye is awake, and after half a second at the latest.</summary>
    [TestCase(3, 2)]
    [TestCase(99, 5)]
    public async Task TheFirstAsk_WaitsForTheEyeToWake(int wakesAtRead, int pauses)
    {
        var (clock, reads) = (Clock(), 0);
        var photo = AttemptWith(clock, () => ++reads >= wakesAtRead ? _awake : _watching);

        var mayAsk = photo.MayAskAsync(CancellationToken.None);
        for (var pause = 0; pause < pauses; pause++)
        {
            await UntilAsync(() => clock.Runs(LookAgain));
            Assert.That(mayAsk.IsCompleted, Is.False, $"in pause {pause + 1}");
            clock.Advance(LookAgain);
        }

        Assert.That(await mayAsk.WaitAsync(Patience), Is.True);
    }

    /// <summary>
    /// An Eye nobody woke is only looked at again, and one that was asked already had its moment. So had one whose
    /// movement is over a second old: a photo that waited long for the camera must not run out of time here.
    /// </summary>
    [TestCase(false, false, 0)]
    [TestCase(true, true, 0)]
    [TestCase(true, false, 2)]
    public async Task AnyOtherAsk_IsMadeAtOnce(bool hasMoved, bool wasAsked, int secondsLater)
    {
        var clock = Clock();
        var photo = AttemptWith(clock, () => _watching, hasMoved);
        if (wasAsked) photo.NoteAsked();
        clock.Advance(TimeSpan.FromSeconds(secondsLater));

        Assert.That(await photo.MayAskAsync(CancellationToken.None).WaitAsync(Patience), Is.True);
    }

    /// <summary>
    /// A look that fails in that moment costs no photo, since the one before it said yes. Another Eye, and quiet, still
    /// keep it from being asked.
    /// </summary>
    [TestCase("unread", true)]
    [TestCase("another Eye", false)]
    [TestCase("quiet", false)]
    public async Task WhatComesMeanwhile_IsHeard(string what, bool isAsked)
    {
        var (clock, reads, isQuiet) = (Clock(), 0, false);
        var then = what switch
        {
            "unread" => HealthRead.Unread(new TimeoutException()),
            "another Eye" => EventPhotosRig.HealthWith([DevicePart.HeadPosition]),
            _ => _awake
        };
        var photo = AttemptWith(clock, () => ++reads == 1 ? _watching : then, wasHushed: () => isQuiet);

        var mayAsk = photo.MayAskAsync(CancellationToken.None);
        await UntilAsync(() => clock.Runs(LookAgain));
        isQuiet = what == "quiet";
        clock.Advance(LookAgain);

        Assert.That(await mayAsk.WaitAsync(Patience), Is.EqualTo(isAsked));
    }

    /// <summary>The attempt at a photo of an Eye that says this each time it is read.</summary>
    private PhotoAttempt AttemptWith(DeadlineClock clock, Func<HealthRead> read, bool hasMoved = true,
        Func<bool>? wasHushed = null)
    {
        var hold = new PhotoLock(_watching, () => Task.FromResult(read()), opensByItself: false, clock);
        return new PhotoAttempt(hold, wasHushed ?? (() => false)) { MovedAt = hasMoved ? clock.GetUtcNow() : null };
    }

    private static DeadlineClock Clock() => new(new DateTimeOffset(2027, 1, 10, 18, 0, 0, TimeSpan.Zero));

    private static async Task UntilAsync(Func<bool> holds)
    {
        using var over = new CancellationTokenSource(Patience);
        while (!holds()) await Task.Delay(TimeSpan.FromMilliseconds(2), over.Token).ConfigureAwait(false);
    }
}
