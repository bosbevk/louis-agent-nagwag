namespace Nagwag.Bench.Cli.Messages.Awake.Holes.Notes;

/// <summary>One thing told: its number, its time, the sensors that woke the watchman and the sentence.</summary>
public sealed record NoteHoles(int Number, string At, string Sensors, string Sentence);
