namespace Nagwag.Devices.Drivers.InfraredLights.History;

/// <summary>
/// Which generation the history must hold, and whether that generation's commit is confirmed on the disk. A start
/// trusts the history only when this is committed and names the history's own generation.
/// </summary>
public sealed record CommitRecord(int Generation, bool Committed);
