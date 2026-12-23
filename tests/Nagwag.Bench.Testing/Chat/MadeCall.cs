namespace Nagwag.Bench.Testing.Chat;

/// <summary>
/// A tool the model called, whether or not a person was asked about it: what it was given, and what came back.
/// </summary>
/// <param name="Id">The model's own id for the call, so one that was asked about first is still one call.</param>
/// <param name="Tool">The tool's name, as the model knows it.</param>
/// <param name="Input">What the tool was given, as JSON.</param>
/// <param name="Result">
/// The whole answer as the model read it, a person's no and a failure's words too; none when no answer came.
/// </param>
/// <param name="Failed">Whether that answer is a failure, as when the Eye refuses a call.</param>
public sealed record MadeCall(string Id, string Tool, string Input, string? Result, bool Failed)
{
    /// <summary>
    /// Whether the model got an answer to it that isn't a failure; a person's no is one. It is worked out, so it is no
    /// property, which a kept run would then hold too.
    /// </summary>
    public bool CameBack() => Result is not null && !Failed;
}
