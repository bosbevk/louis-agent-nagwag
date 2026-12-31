namespace Nagwag.Bench.Checks.Messages.Holes.Visits;

/// <summary>One photo, what each saw in it and all that was read of it.</summary>
public sealed record VisitPhotoHoles(int Number, bool HasPeople, string Verdict, string Finder, string Model,
    string Answered, string Seconds, string Lines);
