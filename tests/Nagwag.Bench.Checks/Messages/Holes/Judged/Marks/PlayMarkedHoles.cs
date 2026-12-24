namespace Nagwag.Bench.Checks.Messages.Holes.Judged.Marks;

/// <summary>A play by its number, the judge's mark beside what code found, and what a person checks it by.</summary>
public sealed record PlayMarkedHoles(
    int Play,
    int Plays,
    string Given,
    string Facts,
    string Criterion,
    string Answer,
    string? Reason);
