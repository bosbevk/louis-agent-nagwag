namespace Nagwag.Devices.Service.Messages.AdjustedPicture.Holes.Arguments;

/// <summary>A word that isn't one of the choices: its full name, what was sent, and the choices there are.</summary>
public sealed record ChoiceUnknownHoles(string Name, string Sent, string Choices);
