using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Telling;

/// <summary>
/// Whoever is told of the heat hears of one moment: a round of the watch that comes in the middle is in all of what
/// they hear, or in none of it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class OneMomentTests
{
    /// <summary>How often a round meets a reader.</summary>
    private const int Rounds = 2_000;

    /// <summary>The most often one reader asks before it gives up on ever hearing of the round.</summary>
    private const int MostReads = 1_000_000;

    /// <summary>How long, in real time, a call may take that never comes near it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>What is told before the round: a cool Pi, and no stop.</summary>
    private static readonly Told Cool = new(60, WarmthStage.Normal, HasAStop: false);

    /// <summary>What is told after it: a Pi that is too hot, and the stop that this brought.</summary>
    private static readonly Told TooHot = new(75, WarmthStage.Stopped, HasAStop: true);

    /// <summary>
    /// The heat is read again and again while one round takes the Pi from 60 to 75. Nobody ever hears 60 beside a stop,
    /// or 75 without one.
    /// </summary>
    [Test]
    public async Task ARoundInTheMiddle_IsInAllOfItOrInNone()
    {
        List<Told> torn = [];
        var met = 0;
        for (var round = 0; round < Rounds && torn.Count == 0; round++)
        {
            var heard = await ReadThroughARoundAsync();
            torn.AddRange(heard.Where(told => told != Cool && told != TooHot));
            if (heard.Contains(Cool) && heard.Contains(TooHot)) met++;
        }

        Assert.That(torn, Is.Empty);
        Assert.That(met, Is.GreaterThan(Rounds / 2), "rounds that came while somebody was reading");
    }

    /// <summary>Reads a new heat over and over while its Pi is read at 75, and gives all that was heard.</summary>
    private static async Task<HashSet<Told>> ReadThroughARoundAsync()
    {
        var clock = new FakeTimeProvider();
        var heat = new CameraHeat(HeatLimits.Highest, clock);
        heat.JudgePi(new PiTemperature(60, clock.GetTimestamp()));
        heat.HearOfARoundsEnd();

        HashSet<Told> heard = [];
        var begun = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reading = Task.Run(() =>
        {
            for (var read = 0; read < MostReads && !heard.Contains(TooHot); read++)
            {
                heard.Add(Read(heat));
                begun.TrySetResult();
            }
        });

        await begun.Task.WaitAsync(Patience);
        heat.JudgePi(new PiTemperature(75, clock.GetTimestamp()));
        await reading.WaitAsync(Patience);
        return heard;
    }

    /// <summary>What is told in one read.</summary>
    private static Told Read(CameraHeat heat)
    {
        var warmth = heat.ReadWarmth();
        return new Told(ToldWarmth.ChipOf(warmth, Thermometer.PiChip).Celsius, warmth.Camera?.Stage,
            warmth.Camera?.LastStop is not null);
    }

    /// <summary>The Pi's number, what the camera may do and whether there was a stop, as one read told them.</summary>
    private sealed record Told(double? Celsius, WarmthStage? Stage, bool HasAStop);
}
