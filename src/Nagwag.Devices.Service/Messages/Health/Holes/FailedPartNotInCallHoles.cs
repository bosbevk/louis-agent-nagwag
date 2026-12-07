namespace Nagwag.Devices.Service.Messages.Health.Holes;

/// <summary>
/// A driver's fault named for a part its call doesn't hold: the part named, and the parts of the call.
/// </summary>
public sealed record FailedPartNotInCallHoles(string Part, string CallParts);
