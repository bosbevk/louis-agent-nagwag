namespace Nagwag.Devices.Drivers.IntegrationTests.Bench;

/// <summary>
/// The bench case that shows a part may be driven: the run's folder, from the repository's root, and the case's name in
/// that run's Cases table.
/// </summary>
public sealed record BenchProof(string Folder, string CaseId);
