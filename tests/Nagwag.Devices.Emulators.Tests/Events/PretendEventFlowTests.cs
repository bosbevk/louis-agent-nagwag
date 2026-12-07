using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Emulators.Events;

namespace Nagwag.Devices.Emulators.Tests.Events;

/// <summary>The pretend event flow hands the camera what a test sends, in the order it was sent.</summary>
public class PretendEventFlowTests
{
    /// <summary>
    /// An outcome and a control sent one after the other are read in that order, each as it was sent.
    /// </summary>
    [Test]
    public async Task WhatATestSends_IsReadInItsOrder()
    {
        var flow = new PretendEventFlow();
        FlowInput outcome = new FlowInput.EventOutcome(DeviceEventId.New(), "front-yard", OutcomeKind.Accepted);
        FlowInput control = new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Request);

        flow.Send(outcome);
        flow.Send(control);
        var read = await ReadAsync(flow, 2);

        Assert.That(read, Is.EqualTo(new[] { outcome, control }));
    }

    /// <summary>A reader waits for an input that hasn't been sent yet, and gets it once it is.</summary>
    [Test]
    public async Task AReader_WaitsForTheNextInput()
    {
        var flow = new PretendEventFlow();
        var reading = ReadAsync(flow, 1);
        FlowInput control = new FlowInput.AlertControl(AlertRequestId.New(), AlertControlKind.Clear);

        Assert.That(reading.IsCompleted, Is.False);
        flow.Send(control);

        Assert.That(await reading, Is.EqualTo(new[] { control }));
    }

    /// <summary>A reader that cancels stops waiting.</summary>
    [Test]
    public void AReaderThatCancels_StopsWaiting()
    {
        var flow = new PretendEventFlow();
        using var cancel = new CancellationTokenSource();
        var reading = ReadAsync(flow, 1, cancel.Token);

        cancel.Cancel();

        Assert.That(async () => await reading, Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>The first inputs the flow gives, as many as asked.</summary>
    private static async Task<List<FlowInput>> ReadAsync(
        IEventFlow flow, int count, CancellationToken cancellationToken = default)
    {
        List<FlowInput> read = [];
        await foreach (var input in flow.ReadAllAsync(cancellationToken))
        {
            read.Add(input);
            if (read.Count == count)
                break;
        }

        return read;
    }
}
