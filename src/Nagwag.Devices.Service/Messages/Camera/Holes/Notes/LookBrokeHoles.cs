namespace Nagwag.Devices.Service.Messages.Camera.Holes.Notes;

/// <summary>
/// What broke a look at whether a failed camera is due a trial, cleaned, and how often it is looked at.
/// </summary>
public sealed record LookBrokeHoles(string Error, TimeSpan Period);
