using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Events.Failures;
using Nagwag.Devices.Emulators.Events;

namespace Nagwag.Devices.Emulators.Tests.Events;

/// <summary>
/// The pretend event flow hands the camera what a test sends, in the order it was sent, once it is open; a connection
/// it drops or holds down is lost, as the contract says, and nothing sent meanwhile is lost with it.
/// </summary>
public class PretendEventFlowTests
{
    /// <summary>How long a test waits for a read that should end.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private PretendEventFlow _flow = null!;

    /// <summary>A new pretend flow, not open.</summary>
    [SetUp]
    public void SetUp() => _flow = new PretendEventFlow();

    /// <summary>
    /// An outcome and a control sent one after the other are read in that order, each as it was sent.
    /// </summary>
    [Test]
    public async Task WhatATestSends_IsReadInItsOrder()
    {
        FlowInput outcome = new FlowInput.EventOutcome(DeviceEventId.New(), "front-yard", OutcomeKind.Accepted);
        FlowInput control = new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Request);
        await _flow.OpenAsync(CancellationToken.None);

        _flow.Send(outcome);
        _flow.Send(control);
        var read = await ReadAsync(2);

        Assert.That(read, Is.EqualTo(new[] { outcome, control }));
    }

    /// <summary>A reader waits for an input that hasn't been sent yet, and gets it once it is.</summary>
    [Test]
    public async Task AReader_WaitsForTheNextInput()
    {
        await _flow.OpenAsync(CancellationToken.None);
        var reading = ReadAsync(1);
        FlowInput control = new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Clear);

        Assert.That(reading.IsCompleted, Is.False);
        _flow.Send(control);

        Assert.That(await reading, Is.EqualTo(new[] { control }));
    }

    /// <summary>A reader that cancels stops waiting, as its own cancellation, not as a lost connection.</summary>
    [Test]
    public async Task AReaderThatCancels_StopsWaiting()
    {
        await _flow.OpenAsync(CancellationToken.None);
        using var cancel = new CancellationTokenSource();
        var reading = ReadAsync(1, cancel.Token);

        await cancel.CancelAsync();

        Assert.That(async () => await reading,
            Throws.InstanceOf<OperationCanceledException>().And.Not.InstanceOf<FlowLostException>());
    }

    /// <summary>A read before the flow was opened is refused, while one after it waits.</summary>
    [Test]
    public async Task AReadBeforeTheFlowIsOpen_IsRefused()
    {
        var before = ReadAsync(1);
        await _flow.OpenAsync(CancellationToken.None);
        var after = ReadAsync(1);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await before, Throws.InvalidOperationException);
            Assert.That(after.IsCompleted, Is.False);
        });
    }

    /// <summary>An open while the flow is held down is lost, and the first after it is restored opens it.</summary>
    [Test]
    public async Task AnOpenWhileHeldDown_IsLost_UntilItIsRestored()
    {
        FlowInput control = new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Request);
        _flow.HoldDown();

        var whileDown = _flow.OpenAsync(CancellationToken.None);
        _flow.Restore();
        await _flow.OpenAsync(CancellationToken.None);
        _flow.Send(control);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(async () => await whileDown, Throws.InstanceOf<FlowLostException>());
            Assert.That(await ReadAsync(1), Is.EqualTo(new[] { control }));
            Assert.That(_flow.Attempts, Is.EqualTo(2));
        });
    }

    /// <summary>
    /// A drop ends the read under way as lost, a read after it is refused until the flow is opened again, and what
    /// was sent while it was down is read after that, in its order, with nothing lost.
    /// </summary>
    [Test]
    public async Task ADrop_EndsTheReadAsLost_AndWhatCameMeanwhileIsReadOnceOpenAgain()
    {
        FlowInput first = new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Request);
        FlowInput second = new FlowInput.EventOutcome(DeviceEventId.New(), "front-yard", OutcomeKind.Accepted);
        await _flow.OpenAsync(CancellationToken.None);
        var reading = ReadAsync(1);

        _flow.Drop();
        _flow.Send(first);
        _flow.Send(second);
        var beforeOpening = ReadAsync(1);
        await _flow.OpenAsync(CancellationToken.None);

        await Assert.MultipleAsync(async () =>
        {
            Assert.That(async () => await reading, Throws.InstanceOf<FlowLostException>());
            Assert.That(async () => await beforeOpening, Throws.InvalidOperationException);
            Assert.That(await ReadAsync(2), Is.EqualTo(new[] { first, second }));
        });
    }

    /// <summary>
    /// The first inputs the flow gives, as many as asked, or a timeout once the test's patience runs out, so a read
    /// that should have ended fails the test rather than holding it.
    /// </summary>
    private Task<List<FlowInput>> ReadAsync(int count, CancellationToken cancellationToken = default) =>
        ReadAllOfAsync(count, cancellationToken).WaitAsync(Patience, CancellationToken.None);

    /// <summary>The first inputs the flow gives, as many as asked.</summary>
    private async Task<List<FlowInput>> ReadAllOfAsync(int count, CancellationToken cancellationToken)
    {
        List<FlowInput> read = [];
        await foreach (var input in _flow.ReadAllAsync(cancellationToken))
        {
            read.Add(input);
            if (read.Count == count)
                break;
        }

        return read;
    }
}
