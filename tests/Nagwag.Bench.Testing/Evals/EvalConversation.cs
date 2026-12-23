using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Bench.Testing.Evals;

/// <summary>A conversation to measure the bench's agent by: where the camera faces at first, and its turns.</summary>
public sealed record EvalConversation(string Name, AimAngles Facing, IReadOnlyList<EvalTurn> Turns);
