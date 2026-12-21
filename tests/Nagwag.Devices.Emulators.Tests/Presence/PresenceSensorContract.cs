using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Emulators.Tests.Presence.Rigs;
using NUnit.Framework.Constraints;

namespace Nagwag.Devices.Emulators.Tests.Presence;

/// <summary>
/// What every presence sensor keeps, whatever is in front of it: a reading in time with both halves, no distance when
/// the radar sees nothing, nothing read or checked for a caller that gave up and still answering after, its two
/// parts' health in order, and the radar's reach as its maker declares it. It runs on the pretend sensor and on the
/// real driver over the pretend lines and radar.
/// </summary>
[TestFixture(typeof(PretendEmptyRoomRig))]
[TestFixture(typeof(PretendSomeoneThereRig))]
[TestFixture(typeof(PresenceSensorDriverUnheardRadarRig))]
[TestFixture(typeof(PresenceSensorDriverEmptyRoomRig))]
[TestFixture(typeof(PresenceSensorDriverSomeoneThereRig))]
public sealed class PresenceSensorContract<TRig> where TRig : IPresenceRig, new()
{
    /// <summary>How long a read may take: the device service's presence read deadline, as it is by default.</summary>
    private static readonly TimeSpan ReadDeadline = TimeSpan.FromSeconds(1);

    /// <summary>How long a health check may take: the device service's check deadline, as it is by default.</summary>
    private static readonly TimeSpan CheckDeadline = TimeSpan.FromSeconds(5);

    /// <summary>A read answers within the deadline, with what the radar and the heat sensor each said.</summary>
    [Test]
    public async Task AReading_AnswersInTime_WithBothHalves()
    {
        await using var rig = new TRig();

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
    [Test]
    public async Task ARadarsDistance_IsOnlyWhatItsFramesMeasured()
    {
        await using var rig = new TRig();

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
    [Test]
    public async Task AReadAlreadyCancelled_ReadsNothing()
    {
        await using var rig = new TRig();
        var givenUp = new CancellationToken(canceled: true);

        var reading = async () => await rig.Sensor.ReadAsync(givenUp).WaitAsync(ReadDeadline);

        await Assert.ThatAsync(reading, Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A read cancelled by its caller leaves the sensor reading: the next read answers in time.</summary>
    [Test]
    public async Task AfterACancelledRead_TheNextReadAnswers()
    {
        await using var rig = new TRig();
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
    [Test]
    public async Task Health_AnswersEachPartOnce_InTheContractsOrder()
    {
        await using var rig = new TRig();

        var health = await rig.Sensor.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckDeadline);

        Assert.That(health.Select(part => part.Part), Is.EqualTo(IPresenceSensor.Parts));
    }

    /// <summary>A health check whose caller has already given up checks nothing, and ends as a cancellation.</summary>
    [Test]
    public async Task AHealthCheckAlreadyCancelled_ChecksNothing()
    {
        await using var rig = new TRig();
        var givenUp = new CancellationToken(canceled: true);

        var check = async () => await rig.Sensor.CheckHealthAsync(givenUp).WaitAsync(CheckDeadline);

        await Assert.ThatAsync(check, Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A health check cancelled by its caller leaves the sensor checking: the next answers in time.</summary>
    [Test]
    public async Task AfterACancelledHealthCheck_TheNextOneAnswers()
    {
        await using var rig = new TRig();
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
    [Test]
    public async Task TheRadarsReach_IsFiveMetres()
    {
        await using var rig = new TRig();

        Assert.That(rig.Sensor.RadarReachMetres, Is.EqualTo(5.0));
    }
}
