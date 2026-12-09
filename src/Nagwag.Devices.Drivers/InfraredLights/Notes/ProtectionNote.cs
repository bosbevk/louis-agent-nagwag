namespace Nagwag.Devices.Drivers.InfraredLights.Notes;

/// <summary>One thing the lights' protection did, and the failure behind it, if there was one.</summary>
public sealed record ProtectionNote(ProtectionCause Cause, Exception? Failure = null);
