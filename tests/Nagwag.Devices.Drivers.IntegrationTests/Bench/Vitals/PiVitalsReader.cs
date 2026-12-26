using System.Globalization;
using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Vitals;

/// <summary>
/// Reads how warm the Pi is and how its memory stands, from the kernel's own files below this root. What it can't read
/// is left out, never given as 0.
/// </summary>
public sealed class PiVitalsReader(string root, IReadOnlyCollection<string> watchedPrograms)
{
    /// <summary>What the kernel counts memory in.</summary>
    private const string Kilobytes = "kB";

    /// <summary>What is read of each watched program.</summary>
    private static readonly VitalsInstrument[] OfAProcess =
    [
        VitalsInstrument.ResidentMemory, VitalsInstrument.PeakResidentMemory, VitalsInstrument.AnonymousMemory,
        VitalsInstrument.FileMemory
    ];

    /// <summary>What each counter stood at when it could last be read.</summary>
    private readonly Dictionary<VitalsInstrument, decimal> _lastCounts = [];

    /// <summary>The processor's temperature in millidegrees Celsius, as the kernel gives it.</summary>
    public decimal? ReadTemperature()
    {
        string processor = VitalsInstrument.CpuTemperature.Wire();
        string? zone = List(PathOf("sys", "class", "thermal"), "thermal_zone*")
            .FirstOrDefault(zone => ReadText(Path.Combine(zone, "type"))?.Trim() == processor);

        return zone is null ? null : Parse(ReadText(Path.Combine(zone, "temp")));
    }

    /// <summary>
    /// The Pi's memory, and that of every watched program that runs now. A counter is given as what it grew by since
    /// it was last read, so the first time it is left out.
    /// </summary>
    public IReadOnlyList<Reading> ReadMemory()
    {
        string? memory = ReadText(PathOf("proc", "meminfo"));
        string? counters = ReadText(PathOf("proc", "vmstat"));
        string? pressure = ReadText(PathOf("proc", "pressure", "memory"));

        return
        [
            ReadField(memory, VitalsInstrument.MemoryAvailable, Kilobytes),
            ReadField(memory, VitalsInstrument.SwapFree, Kilobytes),
            GrowthOf(ReadField(counters, VitalsInstrument.PagesSwappedOut, "pages")),
            GrowthOf(ReadField(counters, VitalsInstrument.OutOfMemoryKills, "count")),
            GrowthOf(ReadPressure(pressure, "some", VitalsInstrument.MemoryPressureSome)),
            GrowthOf(ReadPressure(pressure, "full", VitalsInstrument.MemoryPressureFull)),
            .. List(PathOf("proc"), "*").SelectMany(ReadProcess)
        ];
    }

    /// <summary>The memory of one process, or nothing when it isn't a watched program's.</summary>
    private IEnumerable<Reading> ReadProcess(string folder)
    {
        bool isProcess = Path.GetFileName(folder).All(char.IsAsciiDigit);
        if (!isProcess || ReadProgram(folder) is not { } program || !watchedPrograms.Contains(program)) return [];

        string? status = ReadText(Path.Combine(folder, "status"));
        return OfAProcess.Select(instrument => ReadField(status, instrument, Kilobytes) with { Program = program });
    }

    /// <summary>The name of the file this process runs, or none when it may not be known.</summary>
    // The kernel cuts the name in comm at 15 characters, which several of our programs share.
    private static string? ReadProgram(string process)
    {
        try
        {
            return File.ResolveLinkTarget(Path.Combine(process, "exe"), returnFinalTarget: true)?.Name;
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            // It ended just now, is the kernel's own, or belongs to another user.
            return null;
        }
    }

    /// <summary>What this counter grew by since it could last be read.</summary>
    private Reading GrowthOf(Reading counted)
    {
        if (counted.Value is not { } count) return counted;

        decimal? grown = _lastCounts.TryGetValue(counted.Instrument, out decimal last) ? count - last : null;
        _lastCounts[counted.Instrument] = count;

        return counted with { Value = grown };
    }

    /// <summary>How long tasks have waited for memory since the Pi started, from the line of this kind.</summary>
    private static Reading ReadPressure(string? text, string kind, VitalsInstrument instrument)
    {
        // The averages before it fade, so only the total can say what came between two readings.
        const string total = "total=";
        string? waited = text?.Split('\n')
            .Select(line => line.Split(' '))
            .FirstOrDefault(words => words[0] == kind)?
            .FirstOrDefault(word => word.StartsWith(total, StringComparison.Ordinal));

        return new Reading(instrument, "microseconds", Parse(waited?[total.Length..]));
    }

    /// <summary>The number that stands behind the instrument's own name in one of the kernel's lists.</summary>
    private static Reading ReadField(string? text, VitalsInstrument instrument, string unit)
    {
        string name = instrument.Wire();
        string? value = text?.Split('\n')
            .Select(line => line.Split([':', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries))
            .FirstOrDefault(words => words.Length > 1 && words[0] == name)?[1];

        return new Reading(instrument, unit, Parse(value));
    }

    /// <summary>A whole number of the kernel's, or none for what isn't one.</summary>
    private static decimal? Parse(string? text) =>
        decimal.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out decimal number) ? number : null;

    /// <summary>What a file holds, or none when it can't be read.</summary>
    private static string? ReadText(string file)
    {
        try
        {
            return File.ReadAllText(file);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>What a folder holds under this pattern, or nothing when it can't be read.</summary>
    private static string[] List(string folder, string pattern)
    {
        try
        {
            return Directory.GetFileSystemEntries(folder, pattern);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>Where a file or folder of the kernel's is, below the root.</summary>
    private string PathOf(params string[] parts) => Path.Combine([root, .. parts]);

    /// <summary>One number the Pi gave, or none where it couldn't be read.</summary>
    public sealed record Reading(VitalsInstrument Instrument, string Unit, decimal? Value)
    {
        /// <summary>The program it was read of, or none for the whole Pi.</summary>
        public string? Program { get; init; }

        /// <summary>What a row calls this reading, led by its program's name when it has one.</summary>
        public string Name => Program is null ? Instrument.Wire() : $"{Program} {Instrument.Wire()}";
    }
}
