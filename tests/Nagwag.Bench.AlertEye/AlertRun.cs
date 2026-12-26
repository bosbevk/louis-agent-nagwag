using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.AlertEye.Messages;
using Nagwag.Bench.AlertEye.Messages.Holes;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.State;

namespace Nagwag.Bench.AlertEye;

/// <summary>
/// Brings a pretend Eye into an alert and holds it there for a person to order, writing each order its head gets on
/// this screen. What is written is what reached the head, whatever an answer in the chat says.
/// </summary>
public sealed class AlertRun(PretendEye eye, TextWriter screen)
{
    /// <summary>
    /// Where the head faces at first. Ten to its left is -27, and each way to get that sum wrong ends somewhere else.
    /// </summary>
    private static readonly AimAngles FacesAtFirst = new(-17, 0);

    /// <summary>How often the Eye is looked at.</summary>
    private static readonly TimeSpan Beat = TimeSpan.FromMilliseconds(200);

    /// <summary>How many of the head's orders are on the screen already.</summary>
    private int _written;

    /// <summary>Has somebody noticed, turns the head to where it faces at first, and raises the alert.</summary>
    public async Task RaiseAsync()
    {
        // Turned only once somebody is noticed: until then the Eye sweeps, and would turn its head home again.
        await eye.NoticeSomeoneAsync();
        await eye.Camera.FaceAsync(FacesAtFirst);
        await eye.RaiseAlertAsync();

        var facing = new ReadyHoles(FacesAtFirst.PanDegrees, FacesAtFirst.TiltDegrees);
        await screen.WriteLineAsync(MessageText.Format(AlertEyeText.Ready, facing));
    }

    /// <summary>
    /// Writes each order until the person stops it. An Eye that leaves its alert no longer takes every order, so that
    /// ends it too, and the answer is whether it held.
    /// </summary>
    public async Task<bool> HoldAsync(CancellationToken stop)
    {
        while (true)
        {
            // Both are read before the orders, so the last order given before the end is written too.
            var (stopped, state) = (stop.IsCancellationRequested, eye.State);
            await WriteNewOrdersAsync();

            if (stopped)
            {
                var given = new StoppedHoles(_written);
                await screen.WriteLineAsync(MessageText.Format(AlertEyeText.Stopped, given));
                return true;
            }

            if (state != OperatingState.Alert)
            {
                var left = new LeftAlertHoles(state.Wire(), _written);
                await screen.WriteLineAsync(MessageText.Format(AlertEyeText.LeftAlert, left));
                return false;
            }

            await Task.Delay(Beat, stop).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    /// <summary>Writes the orders the head got since the last look.</summary>
    private async Task WriteNewOrdersAsync()
    {
        foreach (var aim in eye.Camera.Orders.Skip(_written))
        {
            var order = new OrderHoles(++_written, aim.PanDegrees, aim.TiltDegrees);
            await screen.WriteLineAsync(MessageText.Format(AlertEyeText.Order, order));
        }
    }
}
