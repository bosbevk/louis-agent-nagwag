using LouisAgent.Choices;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Vitals;
using Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Watching;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Holding;

/// <summary>
/// Writes the numbers of one hold into the run's file, under the name of the case that holds the camera. A number that
/// couldn't be read, or a warmth that was never reached, is a row with nothing observed.
/// </summary>
internal sealed class HoldRows(Action<MeasurementRow> write, PiVitalsReader pi, OpenHandles handles, TimeProvider clock)
{
    private const string Celsius = "C";
    private const string Count = "count";
    private const string Minutes = "min";
    private const string Milliseconds = "ms";
    private const string Bytes = "bytes";

    /// <summary>How many millidegrees, as the kernel counts, are in one degree.</summary>
    private const decimal MillidegreesInOne = 1000;

    /// <summary>The run's own, on the machine it runs on.</summary>
    public static HoldRows ForTheRun { get; } = new(BenchMeasurements.ForTheRun.Append, new PiVitalsReader("/", []),
        OpenHandles.OfThisProgram, TimeProvider.System);

    /// <summary>What this program holds and what memory is free, before the camera opens or after it closed.</summary>
    public void WriteStanding(string when)
    {
        var free = pi.ReadMemory().FirstOrDefault(read => read.Instrument == VitalsInstrument.MemoryAvailable);
        Write($"{VitalsInstrument.MemoryAvailable.Wire()} {when}", "kB", free?.Value);
        Write($"runner memory {when}", Bytes, Environment.WorkingSet);
        Write($"handles {when}", Count, handles.Count());
    }

    /// <summary>How many pictures there are by now, how warm the camera and the Pi are, and the handles.</summary>
    public void WriteMoment(PictureTally.Sums soFar)
    {
        Write("pictures so far", Count, soFar.Pictures);
        Write("camera", Celsius, Round(soFar.Celsius));
        Write("Pi beside the camera", Celsius, pi.ReadTemperature() / MillidegreesInOne);
        Write("handles", Count, handles.Count());
    }

    /// <summary>What the pictures came to, beside how many there would be if none was missed.</summary>
    public void WritePictures(PictureTally tally, int aSecond)
    {
        // From the first picture to the last. That first one opens the count, so it comes on top of the rest.
        var sums = tally.SoFar;
        var held = sums.LastAfter - (sums.FirstAfter ?? TimeSpan.Zero);
        Write("held", Minutes, Round(held.TotalMinutes));
        Write("pictures", Count, sums.Pictures, expected: Math.Floor((decimal)held.TotalSeconds * aSecond) + 1);
        Write("longest gap", Milliseconds, Round(sums.LongestGap.TotalMilliseconds));
        Write("lightest picture", Bytes, sums.Lightest);
        Write("usual picture", Bytes, sums.Pictures == 0 ? null : sums.Bytes / sums.Pictures);
        Write("heaviest picture", Bytes, sums.Pictures == 0 ? null : sums.Heaviest);
        Write("first picture after", Milliseconds, Round(sums.FirstAfter?.TotalMilliseconds));
        Write("light settled after", Milliseconds, Round(sums.SettledAfter?.TotalMilliseconds));
        foreach (int mark in PictureTally.Marks)
            Write($"minutes to {mark} C", Minutes, Round(tally.WhenItReached(mark)?.TotalMinutes));
    }

    /// <summary>
    /// How each program the camera started went, the proof's first: 1 for one that was killed, 0 for one that ended by
    /// itself.
    /// </summary>
    public void WriteEnds(IReadOnlyList<WatchedPrograms.ProgramEnd> ends)
    {
        for (int number = 1; number <= ends.Count; number++)
        {
            int? wasKilled = ends[number - 1] switch
            {
                WatchedPrograms.ProgramEnd.ByItself => 0,
                WatchedPrograms.ProgramEnd.Killed => 1,
                _ => null
            };
            Write($"closing {number} killed", Count, wasKilled);
        }
    }

    /// <summary>One number of this case's, taken now.</summary>
    private void Write(string instrument, string unit, decimal? observed, decimal? expected = null) =>
        write(new MeasurementRow(BenchCase.CaseId, Repeat: 0, clock.GetUtcNow(), instrument, unit)
        {
            Expected = expected,
            Observed = observed
        });

    /// <summary>A number to one place, which is as fine as any of these can be told.</summary>
    private static decimal? Round(double? number) => number is { } given ? Math.Round((decimal)given, 1) : null;
}
