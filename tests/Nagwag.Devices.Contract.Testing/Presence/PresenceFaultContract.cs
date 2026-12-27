using System.Diagnostics;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;

namespace Nagwag.Devices.Contract.Testing.Presence;

/// <summary>
/// What every presence sensor keeps once one of its two sensors breaks for good: at most one read fails, naming the
/// broken one, and every other read answers, with the other one still sensing. Each check breaks a sensor of its rig,
/// which whoever runs it makes and lets go.
/// </summary>
public static class PresenceFaultContract
{
    /// <summary>
    /// How long the sensors are read after one breaks: past the two seconds after which a quiet radar counts as
    /// silent.
    /// </summary>
    private static readonly TimeSpan ReadingOn = TimeSpan.FromSeconds(3);

    /// <summary>The pause between two reads, far shorter than the time between two health checks.</summary>
    private static readonly TimeSpan BetweenReads = TimeSpan.FromMilliseconds(50);

    /// <summary>Every check a presence sensor with a broken sensor must pass, each a case under its own name.</summary>
    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData<Func<IPresenceFaultRig, Task>>(ABrokenRadar_CostsOneReadAtMost_AndTheMotionSensorStillAnswers)
            .SetName(nameof(ABrokenRadar_CostsOneReadAtMost_AndTheMotionSensorStillAnswers)),
        new TestCaseData<Func<IPresenceFaultRig, Task>>(ABrokenMotionSensor_CostsOneReadAtMost_AndTheRadarStillAnswers)
            .SetName(nameof(ABrokenMotionSensor_CostsOneReadAtMost_AndTheRadarStillAnswers))
    ];

    /// <summary>With the radar broken, one read fails at most, and the heat sensor still senses somebody.</summary>
    public static Task ABrokenRadar_CostsOneReadAtMost_AndTheMotionSensorStillAnswers(IPresenceFaultRig rig) =>
        CostsOneReadAtMostAsync(rig, DevicePart.Radar, reading => reading.Heat.Detected);

    /// <summary>With the heat sensor broken, one read fails at most, and the radar still senses somebody.</summary>
    public static Task ABrokenMotionSensor_CostsOneReadAtMost_AndTheRadarStillAnswers(IPresenceFaultRig rig) =>
        CostsOneReadAtMostAsync(rig, DevicePart.HeatSensor, reading => reading.Radar.Detected);

    /// <summary>
    /// Breaks this sensor and reads on with no health check in between, then asks for the health: at most one read
    /// failed and it named that sensor, the other one sensed somebody at every other read, and the health says which of
    /// the two is broken.
    /// </summary>
    private static async Task CostsOneReadAtMostAsync(
        IPresenceFaultRig rig, DevicePart broken, Func<PresenceReading, bool> theOtherSenses)
    {
        // A sensor's fault is its turn from ok, so both are seen ok before one breaks.
        var before = await HealthOfAsync(rig);
        Assert.That(before.Select(part => part.Condition), Is.All.EqualTo(PartCondition.Ok));
        rig.Break(broken);

        var failed = new List<DevicePart>();
        var missed = 0;
        var since = Stopwatch.StartNew();
        bool isLast;
        do
        {
            // Asked before the read, so the last read starts after the whole time, however busy the machine is.
            isLast = since.Elapsed >= ReadingOn;
            try
            {
                var reading = await rig.Sensor.ReadAsync(CancellationToken.None)
                    .WaitAsync(PresenceSensorContract.ReadDeadline);
                missed += theOtherSenses(reading) ? 0 : 1;
            }
            catch (PartFailedException failure)
            {
                failed.Add(failure.Part);
            }

            await Task.Delay(BetweenReads);
        } while (!isLast);

        var after = await HealthOfAsync(rig);
        Assert.Multiple(() =>
        {
            Assert.That(failed, Is.Empty.Or.EqualTo(new[] { broken }), "One read fails at most, the broken one's.");
            Assert.That(missed, Is.Zero, "Every other read senses somebody by the good sensor.");
            Assert.That(after.Select(part => part.Part), Is.EqualTo(IPresenceSensor.Parts));
            Assert.That(after.Where(part => part.Part == broken).Select(part => part.Condition),
                Has.None.EqualTo(PartCondition.Ok), "The health says which sensor is broken.");
        });
    }

    /// <summary>What the sensor's health check answers now.</summary>
    private static Task<IReadOnlyList<PartHealth>> HealthOfAsync(IPresenceFaultRig rig) =>
        rig.Sensor.CheckHealthAsync(CancellationToken.None).WaitAsync(PresenceSensorContract.CheckDeadline);
}
