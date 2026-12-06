namespace Nagwag.Devices.Contract.Thermal;

/// <summary>The thermal sensor's grid of cells, 32 across and 24 down, on which every hotspot lies.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public static class ThermalGrid
{
    /// <summary>How many cells across.</summary>
    public const int Columns = 32;

    /// <summary>How many cells down.</summary>
    public const int Rows = 24;
}
