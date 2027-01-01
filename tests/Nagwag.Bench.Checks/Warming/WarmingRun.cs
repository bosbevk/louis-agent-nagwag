using System.Globalization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Messages.Holes.Warming;
using Nagwag.Bench.Checks.Messages.Warming;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;

namespace Nagwag.Bench.Checks.Warming;

/// <summary>
/// Reads every 10 seconds how warm the Eye is and what its Pi has left, writes each as one line, and stops when the
/// camera gets too warm.
/// </summary>
/// <param name="screen">Where the person reads how it goes.</param>
/// <param name="readHealthAsync">The Eye's own health, or none when it can't be read.</param>
/// <param name="readPiAsync">Its Pi's counts, or none when they can't be read.</param>
/// <param name="clock">The steady time, and the time of day of each line.</param>
public sealed class WarmingRun(TextWriter screen, Func<Task<HealthReply?>> readHealthAsync,
    Func<CancellationToken, Task<PiCounts?>> readPiAsync, TimeProvider clock)
{
    /// <summary>The camera's warmth that ends the test, the one at which the Eye closes its camera too.</summary>
    public const double MostCelsius = 48;

    /// <summary>After so many rows in a row with no warmth, nobody watches over it any more.</summary>
    private const int MostBlindRows = 3;

    private static readonly TimeSpan Every = TimeSpan.FromSeconds(10);

    private readonly List<WarmingRow> _rows = [];

    // How many movements came since the first look at the log, none before it, and the newest one's number.
    private long? _moved;
    private long? _newestMovement;

    /// <summary>Reads for so many minutes, and says whether the Eye stayed cool and never slowed itself.</summary>
    public async Task<EvalVerdict> RunAsync(int minutes, CancellationToken stopping)
    {
        var starts = new WarmingStartsHoles(minutes, MostCelsius);
        Say(MessageText.Format(WarmingUserText.Starts, starts));
        var (began, lasts) = (clock.GetTimestamp(), TimeSpan.FromMinutes(minutes));
        try
        {
            while (Every * _rows.Count <= lasts)
            {
                // Counted from the start, so a slow answer makes no later row late.
                var wait = Every * _rows.Count - clock.GetElapsedTime(began);
                if (wait > TimeSpan.Zero) await Task.Delay(wait, clock, stopping);

                await ReadAsync(stopping);
                if (_rows[^1].Camera >= MostCelsius) return End(EvalVerdict.Missed, WarmingUserText.TooWarm);
                if (_rows.Count >= MostBlindRows && _rows.TakeLast(MostBlindRows).All(row => row.IsBlind))
                    return End(EvalVerdict.Unfinished, WarmingUserText.Blind);
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            return End(EvalVerdict.Unfinished, WarmingUserText.Stopped);
        }

        if (_rows.Any(row => row.Pi is { Throttled: not PiCounts.NeverThrottled }))
            return End(EvalVerdict.Missed, WarmingUserText.WasThrottled);

        // A row that missed something says nothing of its ten seconds, so then the test is no pass.
        return _rows.Any(row => row.HasAGap)
            ? End(EvalVerdict.Unfinished, WarmingUserText.HadGaps)
            : End(EvalVerdict.Passed, WarmingUserText.StayedCool);
    }

    /// <summary>Reads everything once, and writes its line.</summary>
    private async Task ReadAsync(CancellationToken stopping)
    {
        var at = clock.GetLocalNow();
        var (health, pi) = (readHealthAsync(), readPiAsync(stopping));
        await Task.WhenAll(health, pi);
        var temperatures = (await health)?.Warmth.Temperatures;
        var row = new WarmingRow(Find(Thermometer.CameraChip), Find(Thermometer.PiChip), await pi);
        int? busy = row.Pi is { } now && _rows.LastOrDefault(one => one.Pi is not null)?.Pi is { } earlier
            ? now.BusyPercentSince(earlier)
            : null;
        _rows.Add(row);

        TellMovements(row.Pi?.Movements);
        var line = new WarmingRowHoles(at.ToString("HH:mm:ss", CultureInfo.InvariantCulture), Tell(row.Camera),
            Tell(row.PiCelsius), Tell(busy), Tell(row.Pi?.FreeMegabytes), Tell(row.Pi?.FreeCameraMegabytes),
            row.Pi?.Throttled ?? Tell(null), TellMoved());
        Say(MessageText.Format(WarmingUserText.Row, line));

        double? Find(Thermometer of) => temperatures?.FirstOrDefault(one => one.Of == of)?.Celsius.Value;
    }

    /// <summary>Writes each movement that wasn't written yet; those from before the test only give the count.</summary>
    private void TellMovements(IReadOnlyList<CountedMovement>? movements)
    {
        if (movements is null) return;

        if (_moved is null) (_moved, _newestMovement) = (0, movements.LastOrDefault()?.Number);
        foreach (var movement in movements)
        {
            if (movement.Number <= _newestMovement) continue;

            // Where the log's end told of none before, this one is the first that came.
            _moved += movement.Number - (_newestMovement ?? movement.Number - 1);
            _newestMovement = movement.Number;
            Say(movement.Line);
        }
    }

    private string TellMoved() => Tell(_moved);

    /// <summary>Writes the warmest and the least of all rows, and how the test ended.</summary>
    private EvalVerdict End(EvalVerdict verdict, WarmingUserText how)
    {
        var ends = new WarmingEndsHoles(Tell(_rows.Max(row => row.Camera)), Tell(_rows.Max(row => row.PiCelsius)),
            Tell(_rows.Min(row => row.Pi?.FreeMegabytes)), Tell(_rows.Min(row => row.Pi?.FreeCameraMegabytes)),
            TellMoved(), _rows.Count(row => row.HasAGap), _rows.Count);
        Say(MessageText.Format(WarmingUserText.Ends, ends));
        Say(MessageText.Format(how));
        return verdict;
    }

    private static string Tell(double? number) => number is { } value
        ? value.ToString("0.#", CultureInfo.InvariantCulture)
        : MessageText.Template(WarmingUserText.NotRead);

    private void Say(string line) => screen.WriteLine(line);
}
