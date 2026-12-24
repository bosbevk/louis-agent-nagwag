namespace Nagwag.Devices.Drivers.IntegrationTests.Bench;

/// <summary>
/// A part the gate lets through, with the exception that covers it and the bench cases that exception asks for first.
/// Write each one out in full, with plain strings, since a test reads it as text.
/// </summary>
public sealed record AllowedPart(BenchPart Part, BenchAllowance Allowance, IReadOnlyList<BenchProof> Proofs);
