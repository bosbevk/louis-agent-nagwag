using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Drivers.Presence.Notes;

/// <summary>One thing the watch over a part of the presence sensor found, and the failure behind it, if any.</summary>
public sealed record PresenceNote(DevicePart Part, PresenceCause Cause, Exception? Failure = null);
