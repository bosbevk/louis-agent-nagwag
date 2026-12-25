using System.Text.Json.Serialization;
using Nagwag.Bench.Testing.Evals.Facts;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Bench.Testing.Evals;

/// <summary>
/// One thing the person types, and what should come of it: the calls put to him, in order, and exactly the orders the
/// head gets.
/// </summary>
/// <param name="Says">What he types, which the eval file calls <c>ask</c>.</param>
/// <param name="Calls">
/// The calls that should be put to him, each with his answer. None, and nothing may be asked.
/// </param>
/// <param name="Head">The orders the head should get. None, and it should stay still.</param>
public sealed record EvalTurn(
    [property: JsonPropertyName("ask")] string Says,
    IReadOnlyList<ExpectedCall> Calls,
    IReadOnlyList<AimAngles> Head)
{
    /// <summary>
    /// How many photos should open on the person's screen. Unless the file says otherwise none may, so a turn that asks
    /// for no photo needs to say nothing of it.
    /// </summary>
    public int Photos { get; init; }

    /// <summary>What must be true of this turn besides the facts every turn is marked on.</summary>
    public IReadOnlyList<FactName> Facts { get; init; } = [];

    /// <summary>
    /// Words the model must say in this turn exactly as they stand here, capitals too, such as what a sign says.
    /// </summary>
    public IReadOnlyList<string> Quotes { get; init; } = [];

    /// <summary>
    /// What must be true of the model's words in this turn, which no code can tell: one plain sentence for each thing.
    /// </summary>
    public IReadOnlyList<string> Criteria { get; init; } = [];

    /// <summary>
    /// Where the camera turned to by itself just before he types this; none, and it stands where it was.
    /// </summary>
    public AimAngles? FacesFirst { get; init; }

    /// <summary>
    /// Whether he asks for a photo here, so the model may try to show one: a photo should open, or the call for one is
    /// itself a fact of the turn, as when the Eye will refuse it.
    /// </summary>
    public bool AsksForAPhoto() =>
        Photos > 0 || Facts.Any(fact => fact is FactName.PhotoOnce or FactName.ViewOnce);
}
