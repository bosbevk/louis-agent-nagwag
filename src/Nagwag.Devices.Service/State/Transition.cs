using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.State;

/// <summary>
/// The change one row of the table allows: the row's number, the state it leaves and the state it enters, which is
/// the same one for a row that keeps the state.
/// </summary>
public sealed record Transition(int Row, OperatingState From, OperatingState To);
