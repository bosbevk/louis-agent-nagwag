namespace Nagwag.Packs.Watch.Messages.Doing.Holes;

/// <summary>Which small photo it is, when it was taken, and the note that it is a whole one, or nothing.</summary>
public sealed record DoingPhotoHoles(long Number, string Time, string Whole);
