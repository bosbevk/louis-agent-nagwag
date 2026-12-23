namespace Nagwag.Bench.Testing.Chat;

/// <summary>
/// A tool the model called, whether or not a person was asked about it, and whether an answer to the call came back.
/// </summary>
/// <param name="Id">The model's own id for the call, so one that was asked about first is still one call.</param>
/// <param name="Tool">The tool's name, as the model knows it.</param>
/// <param name="CameBack">
/// Whether the model got an answer to it that isn't a failure. When the Eye refuses a call it failed; a person's no is
/// an answer.
/// </param>
public sealed record MadeCall(string Id, string Tool, bool CameBack);
