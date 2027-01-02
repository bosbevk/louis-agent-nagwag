namespace Nagwag.Packs.Watch.Messages.CloseUps.Holes;

/// <summary>One close-up as the model reads it: what the detector guesses, how surely, and where.</summary>
public sealed record CloseUpHoles(int Number, string FromPhoto, string Kind, int Percent, int Across, int Down);
