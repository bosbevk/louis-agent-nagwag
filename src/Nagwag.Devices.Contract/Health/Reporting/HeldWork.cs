using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Contract.Health.Reporting;

/// <summary>
/// The camera's own work its controller stopped trying, in the state it was held in, and the code of where it failed.
/// It is software, no part's fault, so it never moves the device's readiness.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record HeldWork(OperatingState State, WorkFailure Error);
