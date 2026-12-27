using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.State;

/// <summary>
/// The camera's state, its generation and its lease change together: a change the table allows ends the old lease
/// and starts a new one, a row that keeps the state keeps both, and an input with no row changes nothing.
/// </summary>
public class CameraStatesTests
{
    private FakeTimeProvider _clock = null!;
    private CameraStates _states = null!;

    /// <summary>A fresh camera state, on a clock that moves only when a test moves it.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider();
        _states = new CameraStates(_clock);
    }

    /// <summary>Lets the state and its lease go.</summary>
    [TearDown]
    public void TearDown() => _states.Dispose();

    /// <summary>A camera starts in Boot, at the first generation, with a lease that is still running.</summary>
    [Test]
    public void ACamera_StartsInBoot_AtTheFirstGeneration()
    {
        Assert.That(_states.Current, Is.EqualTo(OperatingState.Boot));
        Assert.That(_states.Ticket.Generation, Is.EqualTo(1));
        Assert.That(_states.Ticket.Lease.IsCancellationRequested, Is.False);
    }

    /// <summary>
    /// A change moves the state, counts the next generation, ends the old lease and starts a new one.
    /// </summary>
    [Test]
    public void AChange_MovesTheState_AndEndsTheOldLease()
    {
        var before = _states.Ticket;

        var changed = _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out var transition);

        Assert.That(changed, Is.True);
        Assert.That(transition, Is.EqualTo(new Transition(1, OperatingState.Boot, OperatingState.Watching)));
        Assert.That(_states.Current, Is.EqualTo(OperatingState.Watching));
        Assert.That(_states.Ticket.Generation, Is.EqualTo(2));
        Assert.That(before.Lease.IsCancellationRequested, Is.True);
        Assert.That(_states.Ticket.Lease.IsCancellationRequested, Is.False);
    }

    /// <summary>
    /// A ticket says the state it was made in, read with its generation in one go, so the two always belong
    /// together.
    /// </summary>
    [Test]
    public void ATicket_SaysItsState()
    {
        var inBoot = _states.Ticket;

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        var inWatching = _states.Ticket;

        Assert.Multiple(() =>
        {
            Assert.That(inBoot.State, Is.EqualTo(OperatingState.Boot));
            Assert.That(inWatching.State, Is.EqualTo(OperatingState.Watching));
            Assert.That(inWatching.Generation, Is.EqualTo(inBoot.Generation + 1));
        });
    }

    /// <summary>
    /// A ticket says when its state began: Boot when the camera started, a new state when the change was made, and a
    /// row that keeps the state keeps its start.
    /// </summary>
    [Test]
    public void ATicket_SaysWhenItsStateBegan()
    {
        var started = _clock.GetUtcNow();
        _clock.Advance(TimeSpan.FromSeconds(5));
        var inBoot = _states.Ticket;

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        var changedAt = _clock.GetUtcNow();
        _clock.Advance(TimeSpan.FromSeconds(3));
        _states.TryChange(StateInput.WorkFailed(isCurrentGeneration: true), out _);

        Assert.Multiple(() =>
        {
            Assert.That(inBoot.Since, Is.EqualTo(started));
            Assert.That(_states.Ticket.Since, Is.EqualTo(changedAt));
        });
    }

    /// <summary>An input with no row leaves the state, its generation and its lease as they were.</summary>
    [Test]
    public void AnInputWithNoRow_ChangesNothing()
    {
        var before = _states.Ticket;

        var changed = _states.TryChange(StateInput.PresenceSensed(isNewVisit: true), out var transition);

        Assert.That(changed, Is.False);
        Assert.That(transition, Is.Null);
        Assert.That(_states.Current, Is.EqualTo(OperatingState.Boot));
        Assert.That(_states.Ticket, Is.EqualTo(before));
        Assert.That(before.Lease.IsCancellationRequested, Is.False);
    }

    /// <summary>A row that keeps the state is answered, and keeps its generation and its lease running.</summary>
    [Test]
    public void ARowThatKeepsTheState_KeepsItsGenerationAndLease()
    {
        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        _states.TryChange(StateInput.AlertRequested(isNewRequest: true), out _);
        var inAlert = _states.Ticket;

        var changed = _states.TryChange(StateInput.AlertCleared(clearsLastCause: false), out var transition);

        Assert.That(changed, Is.True);
        Assert.That(transition, Is.EqualTo(new Transition(20, OperatingState.Alert, OperatingState.Alert)));
        Assert.That(_states.Ticket, Is.EqualTo(inAlert));
        Assert.That(inAlert.Lease.IsCancellationRequested, Is.False);
    }

    /// <summary>
    /// An ended lease's source is let go, and its token still reads as cancelled and still cancels whatever it is
    /// joined to, so a ticket held from before the change stops its work rather than failing.
    /// </summary>
    [Test]
    public void AnEndedLease_StillCancelsWhatItIsJoinedTo()
    {
        var before = _states.Ticket;
        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);

        using var joined = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None, before.Lease);

        Assert.That(before.Lease.IsCancellationRequested, Is.True);
        Assert.That(joined.IsCancellationRequested, Is.True);
    }

    /// <summary>
    /// A ticket of the state now is current while the gate is held, and one from before a change is not.
    /// </summary>
    [Test]
    public void ATicket_IsCurrentUntilTheStateChanges()
    {
        var before = _states.Ticket;
        var currentBefore = IsCurrent(before);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);

        Assert.That(currentBefore, Is.True);
        Assert.That(IsCurrent(before), Is.False);
        Assert.That(IsCurrent(_states.Ticket), Is.True);
    }

    /// <summary>A row that keeps the state leaves its ticket current.</summary>
    [Test]
    public void ARowThatKeepsTheState_LeavesItsTicketCurrent()
    {
        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        _states.TryChange(StateInput.AlertRequested(isNewRequest: true), out _);
        var inAlert = _states.Ticket;

        _states.TryChange(StateInput.AlertRequested(isNewRequest: true), out _);

        Assert.That(IsCurrent(inAlert), Is.True);
    }

    /// <summary>When fifty ask to leave Boot at once, exactly one change is made.</summary>
    [Test]
    public async Task ManyChangingAtOnce_ExactlyOneChanges()
    {
        var ready = StateInput.PartsReady(afterFirstCheck: true);

        var changes = await Task.WhenAll(
            Enumerable.Range(0, 50).Select(asker => Task.Run(() => _states.TryChange(ready, out _))));

        Assert.That(changes.Count(changed => changed), Is.EqualTo(1));
        Assert.That(_states.Ticket.Generation, Is.EqualTo(2));
    }

    /// <summary>Asks, with the gate held, whether the ticket is the current one.</summary>
    private bool IsCurrent(StateTicket ticket)
    {
        using var held = _states.Hold();
        return held.IsCurrent(ticket);
    }
}
