using System.Globalization;
using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;

/// <summary>
/// One reading of a bench run, and what it was held to. What wasn't read or expected is left out, never set to 0.
/// </summary>
public sealed record MeasurementRow(string CaseId, int Repeat, DateTimeOffset Utc, string Instrument, string Unit)
{
    /// <summary>What would end a cell, or its whole line, early.</summary>
    private static readonly char[] CellBreaks = [',', '\r', '\n'];

    /// <summary>The number the reading was held to, given by whoever owns that limit.</summary>
    public decimal? Expected { get; init; }

    /// <summary>The number that was read.</summary>
    public decimal? Observed { get; init; }

    /// <summary>How far the reading is above what was expected, once both are known.</summary>
    public decimal? Deviation => Observed - Expected;

    /// <summary>What the case came to. A sample, which is held to nothing, has none.</summary>
    public BenchVerdict? Verdict { get; init; }

    /// <summary>
    /// The row as one whole line of the file, its cells in the header's order. A name that would break the line is
    /// refused.
    /// </summary>
    internal string WriteAsLine()
    {
        // A UTC DateTime is written with a Z, where a DateTimeOffset would end in +00:00.
        string utc = Utc.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);
        string?[] cells =
        [
            CaseId, Write(Repeat), utc, Instrument, Unit, Write(Expected), Write(Observed), Write(Deviation),
            Verdict?.Wire()
        ];

        if (cells.FirstOrDefault(cell => cell?.IndexOfAny(CellBreaks) >= 0) is { } broken)
            throw new ArgumentException($"'{broken}' holds a comma or a line break, which would split its row");

        return $"{string.Join(',', cells)}\n";
    }

    /// <summary>A number with a point, whatever language the machine speaks, or nothing for one nobody has.</summary>
    private static string? Write(decimal? number) => number?.ToString(CultureInfo.InvariantCulture);
}
