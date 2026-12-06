namespace Nagwag.Devices.Service.Messages.Speech.Holes;

/// <summary>A text refused for its length: how many characters it had, and the most the speaker says at once.</summary>
public sealed record TooLongHoles(int Characters, int MaxCharacters);
