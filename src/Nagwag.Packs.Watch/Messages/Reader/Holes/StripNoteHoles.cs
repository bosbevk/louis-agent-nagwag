namespace Nagwag.Packs.Watch.Messages.Reader.Holes;

/// <summary>How many rows of pixels the strip has, and how many the whole picture has with it.</summary>
public sealed record StripNoteHoles(int StripRows, int Rows);
