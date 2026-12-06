namespace Nagwag.Devices.Contract.Thermal;

/// <summary>
/// A warm region the thermal sensor sees: where it starts on the grid, how many cells it covers, and its warmest
/// temperature. It lies wholly on the <see cref="ThermalGrid"/>, or it can't be made.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed record Hotspot
{
    /// <summary>
    /// A hotspot from its first column and row, its width and height in cells, and its peak. One that starts off the
    /// grid, covers less than a cell, reaches past its last column or row, or whose peak isn't a finite number is
    /// refused.
    /// </summary>
    public Hotspot(int column, int row, int width, int height, double peakCelsius)
    {
        // A peak that isn't a finite number can't be written into the reading's JSON.
        if (!double.IsFinite(peakCelsius))
            throw new ArgumentOutOfRangeException(nameof(PeakCelsius));

        ArgumentOutOfRangeException.ThrowIfNegative(column, nameof(Column));
        ArgumentOutOfRangeException.ThrowIfNegative(row, nameof(Row));
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1, nameof(Width));
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1, nameof(Height));

        // What is left of the grid from where it starts, so a huge width can't overflow past the check.
        ArgumentOutOfRangeException.ThrowIfGreaterThan(width, ThermalGrid.Columns - column, nameof(Width));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(height, ThermalGrid.Rows - row, nameof(Height));

        Column = column;
        Row = row;
        Width = width;
        Height = height;
        PeakCelsius = peakCelsius;
    }

    /// <summary>The first column it covers, from 0 at the left.</summary>
    public int Column { get; }

    /// <summary>The first row it covers, from 0 at the top.</summary>
    public int Row { get; }

    /// <summary>How many columns it covers.</summary>
    public int Width { get; }

    /// <summary>How many rows it covers.</summary>
    public int Height { get; }

    /// <summary>Its warmest temperature, in degrees Celsius.</summary>
    public double PeakCelsius { get; }
}
