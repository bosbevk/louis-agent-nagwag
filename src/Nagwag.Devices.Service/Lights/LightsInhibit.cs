using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Stop;
using Nagwag.Devices.Service.Messages.Stop.Holes;

namespace Nagwag.Devices.Service.Lights;

/// <summary>
/// Holds the lights dark for good when the service won't run, through the part calls like every call to a driver, so
/// a fault it reports marks the lights down. A device with no lights has nothing to hold.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class LightsInhibit(IInfraredLights? lights, PartCalls calls, TimeProvider time)
{
    /// <summary>The longest anyone waits for the lights to be held dark: a protection, so never a setting.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(2);

    /// <summary>The parts the inhibit is for.</summary>
    private static readonly DevicePart[] Parts = [DevicePart.InfraredLights];

    /// <summary>
    /// Asserts the lights' inhibit, waiting for no other call to the lights, and fails when they don't answer in time.
    /// A call given up on is left alone, and still holds them dark if it gets there later.
    /// </summary>
    public async Task AssertAsync()
    {
        if (lights is null)
            return;

        // The time runs around the part call, never inside it as its deadline: a call with a deadline is refused while
        // an older one to the lights is overdue, and then nobody would hold them dark.
        using var bound = new CancellationTokenSource(Longest, time);
        try
        {
            // On a thread of its own, since a call stuck in the kernel never gives its caller's thread back.
            await Task.Run(() => AssertThroughTheCallsAsync(lights)).WaitAsync(bound.Token);
        }
        catch (OperationCanceledException) when (bound.IsCancellationRequested)
        {
            var never = new InhibitNeverAnsweredHoles(Longest);
            throw new TimeoutException(MessageText.Format(StopMessage.InhibitNeverAnswered, never));
        }
    }

    /// <summary>The inhibit itself, as a part call with no deadline.</summary>
    private Task AssertThroughTheCallsAsync(IInfraredLights asserting) =>
        calls.RunAsync(Parts, _ =>
        {
            asserting.AssertInhibit();
            return Task.CompletedTask;
        }, CancellationToken.None);
}
