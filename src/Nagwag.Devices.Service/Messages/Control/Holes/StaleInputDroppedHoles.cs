using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Messages.Control.Holes;

/// <summary>
/// The controller's own input from an earlier state: what it was, the generation it was made in, and the one now.
/// </summary>
public sealed record StaleInputDroppedHoles(InputKind Input, long Generation, long Current);
