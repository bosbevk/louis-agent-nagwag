namespace Nagwag.Packs.Watch.Messages.Reader.Holes;

/// <summary>The most lines the model is told a list may have, and the most letters a line may.</summary>
public sealed record InstructionsHoles(int MostLines, int TextLetters);
