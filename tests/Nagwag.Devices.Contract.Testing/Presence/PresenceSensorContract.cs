using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;
using NUnit.Framework.Constraints;

namespace Nagwag.Devices.Contract.Testing.Presence;

/// <summary>
/// What every presence sensor keeps, whatever is in front of it: a reading in time with both halves, no distance the
/// radar didn't measure, a caller that gave up let go with the sensor still answering after, its two parts' health in
/// order, and the radar's reach as its maker declares it. A test project runs each check on its own rigs.
/// </summary>
public static class PresenceSensorContract
{
    /// <summary>
    /// How long any presence sensor may take to answer a read. The device service's default wait may not be shorter,
    /// which TheServicesDefaultWaits_AreNoShorterThanThePresenceContracts, in its tests, holds.
    /// </summary>
    public static readonly TimeSpan ReadDeadline = TimeSpan.FromSeconds(1);

    /// <summary>
    /// How long any presence sensor may take to answer a health check. The device service's default wait may not be
    /// shorter, which the same test holds.
    /// </summary>
    public static readonly TimeSpan CheckDeadline = TimeSpan.FromSeconds(5);

    // A check with more waits than the longest one here, two health checks, also needs a longer WholeCheckDeadline on
    // the bench's presence rigs.
    /// <summary>Every check a presence sensor must pass, each a case under its own name.</summary>
    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData<Func<IPresenceRig, Task>>(AReading_AnswersInTime_WithBothHalves)
            .SetName(nameof(AReading_AnswersInTime_WithBothHalves)),
        new TestCaseData<Func<IPresenceRig, Task>>(ARadarsDistance_IsOnlyWhatItsFramesMeasured)
            .SetName(nameof(ARadarsDistance_IsOnlyWhatItsFramesMeasured)),
        new TestCaseData<Func<IPresenceRig, Task>>(AReadAlreadyCancelled_ReadsNothing)
            .SetName(nameof(AReadAlreadyCancelled_ReadsNothing)),
        new TestCaseData<Func<IPresenceRig, Task>>(AfterACancelledRead_TheNextReadAnswers)
            .SetName(nameof(AfterACancelledRead_TheNextReadAnswers)),
        new TestCaseData<Func<IPresenceRig, Task>>(Health_AnswersEachPartOnce_InTheContractsOrder)
            .SetName(nameof(Health_AnswersEachPartOnce_InTheContractsOrder)),
        new TestCaseData<Func<IPresenceRig, Task>>(AHealthCheckAlreadyCancelled_ChecksNothing)
            .SetName(nameof(AHealthCheckAlreadyCancelled_ChecksNothing)),
        new TestCaseData<Func<IPresenceRig, Task>>(AfterACancelledHealthCheck_TheNextOneAnswers)
            .SetName(nameof(AfterACancelledHealthCheck_TheNextOneAnswers)),
        new TestCaseData<Func<IPresenceRig, Task>>(TheRadarsReach_IsFiveMetres)
            .SetName(nameof(TheRadarsReach_IsFiveMetres))
    ];

    /// <summary>A read answers within the deadline, with what the radar and the heat sensor each said.</summary>
    public static async Task AReading_AnswersInTime_WithBothHalves(IPresenceRig rig)
    {
        var reading = await rig.Sensor.ReadAsync(CancellationToken.None).WaitAsync(ReadDeadline);

        Assert.Multiple(() =>
        {
            Assert.That(reading.Radar, Is.Not.Null);
            Assert.That(reading.Heat, Is.Not.Null);
        });
    }

    /// <summary>
    /// A radar gives only the distance its frames measured: exactly 0 metres when it sees nothing, the distance when
    /// it hears someone, and none at all, never 0, when only its line says someone is there.
    /// </summary>
    public static async Task ARadarsDistance_IsOnlyWhatItsFramesMeasured(IPresenceRig rig)
    {
        var reading = await rig.Sensor.ReadAsync(CancellationToken.None).WaitAsync(ReadDeadline);

        IResolveConstraint metres = reading.Radar switch
        {
            { Detected: false } => Is.EqualTo(0.0),
            _ when rig.RadarIsHeard => Is.Not.Null,
            _ => Is.Null
        };
        Assert.That(reading.Radar.Metres, metres);
    }

    /// <summary>A read whose caller has already given up reads nothing, and says so as a cancellation.</summary>
    public static async Task AReadAlreadyCancelled_ReadsNothing(IPresenceRig rig)
    {
        var givenUp = new CancellationToken(canceled: true);

        var reading = async () => await rig.Sensor.ReadAsync(givenUp).WaitAsync(ReadDeadline);

        await Assert.ThatAsync(reading, Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A read cancelled by its caller leaves the sensor reading: the next read answers in time.</summary>
    public static async Task AfterACancelledRead_TheNextReadAnswers(IPresenceRig rig)
    {
        var givenUp = new CancellationToken(canceled: true);
        var cancelled = async () => await rig.Sensor.ReadAsync(givenUp).WaitAsync(ReadDeadline);
        await Assert.ThatAsync(cancelled, Throws.InstanceOf<OperationCanceledException>());

        var next = async () => await rig.Sensor.ReadAsync(CancellationToken.None).WaitAsync(ReadDeadline);

        await Assert.ThatAsync(next, Throws.Nothing);
    }

    /// <summary>
    /// A health check answers within its deadline for the radar and the heat sensor, each once and in the contract's
    /// order, whatever each one's condition.
    /// </summary>
    public static async Task Health_AnswersEachPartOnce_InTheContractsOrder(IPresenceRig rig)
    {
        var health = await rig.Sensor.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckDeadline);

        Assert.That(health.Select(part => part.Part), Is.EqualTo(IPresenceSensor.Parts));
    }

    /// <summary>A health check whose caller has already given up checks nothing, and ends as a cancellation.</summary>
    public static async Task AHealthCheckAlreadyCancelled_ChecksNothing(IPresenceRig rig)
    {
        var givenUp = new CancellationToken(canceled: true);

        var check = async () => await rig.Sensor.CheckHealthAsync(givenUp).WaitAsync(CheckDeadline);

        await Assert.ThatAsync(check, Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A health check cancelled by its caller leaves the sensor checking: the next answers in time.</summary>
    public static async Task AfterACancelledHealthCheck_TheNextOneAnswers(IPresenceRig rig)
    {
        var givenUp = new CancellationToken(canceled: true);
        var cancelled = async () => await rig.Sensor.CheckHealthAsync(givenUp).WaitAsync(CheckDeadline);
        await Assert.ThatAsync(cancelled, Throws.InstanceOf<OperationCanceledException>());

        var next = async () => await rig.Sensor.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckDeadline);

        await Assert.ThatAsync(next, Throws.Nothing);
    }

    /// <summary>
    /// The radar reaches 5 metres, the farthest Hi-Link declares the LD2410C senses, which the pretend radar and the
    /// real one both are.
    /// </summary>
    /// <seealso href="https://www.hlktech.net/index.php?id=1095">Hi-Link, the HLK-LD2410C's page: the farthest sensing distance can reach 5 meters</seealso>
    public static Task TheRadarsReach_IsFiveMetres(IPresenceRig rig)
    {
        Assert.That(rig.Sensor.RadarReachMetres, Is.EqualTo(5.0));

        return Task.CompletedTask;
    }
}
