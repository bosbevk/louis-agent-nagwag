using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Control;

/// <summary>
/// The controller's queue never refuses a write: one written before any reader, while one reads, or after a reader
/// stopped is still there for the next, in the order written, so no input is ever dropped on the way in.
/// </summary>
public class ControlQueueTests
{
    /// <summary>How long a test waits for the queue to hand an input over.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>Writes before a reader, and after a reader stops, all reach the next reader in order.</summary>
    [Test]
    public async Task AWrite_IsNeverRefused_BeforeAReaderOrAfterOneStops()
    {
        var queue = new ControlQueue();
        var ticket = new StateTicket(
            1, OperatingState.Recovery, ControllerRig.NineAtNight, CancellationToken.None, Look: 1);
        ControlInput[] written =
            [Made(StateInput.ClearPeriodEnded()), Made(StateInput.PresenceSensed(isNewVisit: true))];

        queue.Write(written[0]);
        var first = await ReadOneAsync(queue);
        queue.Write(written[1]);
        var second = await ReadOneAsync(queue);

        Assert.That(new[] { first, second }, Is.EqualTo(written));

        ControlInput Made(StateInput input) => new ControlInput.Made(input, ticket);
    }

    /// <summary>One reader takes one input, then stops, as the controller's reader does when it is cancelled.</summary>
    private static async Task<ControlInput> ReadOneAsync(ControlQueue queue)
    {
        using var stop = new CancellationTokenSource(Patience);
        await foreach (var input in queue.ReadAllAsync(stop.Token))
            return input;

        throw new AssertionException("The queue handed nothing over.");
    }
}
