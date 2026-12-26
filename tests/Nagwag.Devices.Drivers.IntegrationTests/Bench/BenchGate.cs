using Nagwag.Devices.Drivers.IntegrationTests.Bench.BoardMark;

namespace Nagwag.Devices.Drivers.IntegrationTests.Bench;

/// <summary>
/// Decides whether a bench case may drive a real part. It opens only for a bench run a person started, on the bench's
/// own marked board, and only for a part decision record 0004 lets on the bench.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class BenchGate
{
    /// <summary>The variable that says a person started a bench run.</summary>
    private const string RunVariable = "NAGWAG_BENCH_RUN";

    /// <summary>What that variable holds for a bench run of the Eye.</summary>
    private const string RunWord = "eye";

    /// <summary>The variable that holds the bench board's mark.</summary>
    private const string MarkVariable = "Composition__BenchBoard";

    /// <summary>The parts a case may drive, each with the exception that covers it and any proof it asks for.</summary>
    private static readonly AllowedPart[] AllowedParts =
    [
        new AllowedPart(BenchPart.Camera, BenchAllowance.RealCamera, []),
        new AllowedPart(BenchPart.Presence, BenchAllowance.PirAndRadar, [])
    ];

    private readonly Func<string, string?> _readVariable;
    private readonly Func<string?, bool> _namesThisBoard;

    /// <summary>A gate that asks the very board it runs on whether the mark names it.</summary>
    public BenchGate(Func<string, string?> readVariable) : this(readVariable, new MarkedBoard().IsNamedBy)
    {
    }

    /// <summary>A gate that is told how to read a variable, and whether a mark names the board it runs on.</summary>
    public BenchGate(Func<string, string?> readVariable, Func<string?, bool> namesThisBoard)
    {
        _readVariable = readVariable;
        _namesThisBoard = namesThisBoard;
    }

    /// <summary>The runner's own gate, over the environment this process was started with.</summary>
    public static BenchGate ForTheRun { get; } = new(Environment.GetEnvironmentVariable);

    /// <summary>
    /// Whether a person started a bench run and this is the bench's marked board. It says nothing of any part, so it is
    /// for what drives none.
    /// </summary>
    public bool IsBenchRun => HasRunWord && IsMarkedBoard;

    // Both are asked every time and nothing is kept, so a change counts at once.
    private bool HasRunWord => _readVariable(RunVariable) == RunWord;
    private bool IsMarkedBoard => _namesThisBoard(_readVariable(MarkVariable));

    /// <summary>Whether a case may drive this part now. Shut, it says why, and never what the mark was.</summary>
    public bool IsOpenFor(BenchPart part, out string shutBecause)
    {
        bool hasRunWord = HasRunWord;
        bool isMarkedBoard = IsMarkedBoard;

        if (!hasRunWord || !isMarkedBoard)
        {
            shutBecause = WhatIsMissing(hasRunWord, isMarkedBoard);
            return false;
        }

        if (!AllowedParts.Any(allowed => allowed.Part == part))
        {
            shutBecause = "no record 0004 exception covers it";
            return false;
        }

        shutBecause = "";
        return true;
    }

    /// <summary>What a person has to mend before the gate opens, by the name of each variable that is wrong.</summary>
    private static string WhatIsMissing(bool hasRunWord, bool isMarkedBoard)
    {
        const string noRun = $"{RunVariable} isn't {RunWord}";
        const string noMark = $"{MarkVariable} doesn't name this board";

        return (hasRunWord, isMarkedBoard) switch
        {
            (true, false) => noMark,
            (false, true) => noRun,
            _ => $"{noRun}, and {noMark}"
        };
    }
}
