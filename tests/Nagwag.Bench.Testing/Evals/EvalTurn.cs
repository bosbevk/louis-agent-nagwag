using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Bench.Testing.Evals;

/// <summary>
/// One thing the person types, and what should come of it: the calls put to him, in order, and exactly the orders the
/// head gets.
/// </summary>
public sealed record EvalTurn(string Says, IReadOnlyList<ExpectedCall> Calls, IReadOnlyList<AimAngles> Head);
