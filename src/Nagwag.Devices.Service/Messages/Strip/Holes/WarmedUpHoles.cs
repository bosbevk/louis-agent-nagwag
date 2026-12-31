namespace Nagwag.Devices.Service.Messages.Strip.Holes;

/// <summary>How many made-up pictures were drawn, and how many milliseconds the first and the last took.</summary>
public sealed record WarmedUpHoles(int Count, long First, long Last);
