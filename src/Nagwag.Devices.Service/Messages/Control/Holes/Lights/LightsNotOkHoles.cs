namespace Nagwag.Devices.Service.Messages.Control.Holes.Lights;

/// <summary>Each part the lights' on needs that isn't ok, with how it is and why, in words.</summary>
public sealed record LightsNotOkHoles(string Parts);
