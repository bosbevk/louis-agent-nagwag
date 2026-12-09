using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Stop;

namespace Nagwag.Devices.Service.Hosting.Stopping;

/// <summary>
/// The device's own stop didn't finish cleanly after a host that stopped cleanly, so the program ends with a failure
/// whoever ran it can see; what failed is beneath it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class OrderlyStopFailedException(Exception beneath)
    : Exception(MessageText.Template(StopMessage.StopFailed), beneath);
