namespace Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Verdicts;

/// <summary>
/// When a photo was taken, in UTC as ISO 8601, and what was made of who is in it: what the person finder and the model
/// say, the verdict, how many more may be there, how many close-ups went along, and on how many photos something was
/// too faint for a box. No word is a model's own.
/// </summary>
public sealed record PhotoJudgedHoles(string PhotoAtUtc, string Verdict, string Finder, string Model, int Maybes,
    int CloseUps, int TooFaint);
