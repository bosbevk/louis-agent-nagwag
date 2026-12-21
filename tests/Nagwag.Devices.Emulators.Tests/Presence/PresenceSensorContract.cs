using Nagwag.Devices.Contract.Presence;

namespace Nagwag.Devices.Emulators.Tests.Presence;

/// <summary>
/// What every presence sensor keeps, whatever is in front of it: a reading in time with both halves, no distance when
/// the radar sees nothing, nothing read or checked for a caller that gave up and still answering after, its two
/// parts' health in order, and the radar's reach as its maker declares it. It runs on the pretend sensor, and the
/// real driver joins as another rig.
/// </summary>
[TestFixture(typeof(PretendEmptyRoomRig))]
[TestFixture(typeof(PretendSomeoneThereRig))]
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
        var sensor = new TRig().Sensor;

        var reading = await sensor.ReadAsync(CancellationToken.None).WaitAsync(ReadDeadline);

        Assert.Multiple(() =>
        {
            Assert.That(reading.Radar, Is.Not.Null);
            Assert.That(reading.Heat, Is.Not.Null);
        });
    }

    /// <summary>
    /// A radar that sees nothing gives no distance: its reading is exactly 0 metres, never a distance it didn't
    /// measure.
    /// </summary>
    [Test]
    public async Task ARadarThatSeesNothing_GivesNoDistance()
    {
        var sensor = new TRig().Sensor;

        var reading = await sensor.ReadAsync(CancellationToken.None).WaitAsync(ReadDeadline);

        Assert.That(reading.Radar,
            Has.Property(nameof(RadarReading.Detected)).True.Or.Property(nameof(RadarReading.Metres)).EqualTo(0.0));
    }

    /// <summary>A read whose caller has already given up reads nothing, and says so as a cancellation.</summary>
    [Test]
    public void AReadAlreadyCancelled_ReadsNothing()
    {
        var sensor = new TRig().Sensor;
        var givenUp = new CancellationToken(canceled: true);

        var reading = async () => await sensor.ReadAsync(givenUp).WaitAsync(ReadDeadline);

        Assert.That(reading, Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A read cancelled by its caller leaves the sensor reading: the next read answers in time.</summary>
    [Test]
    public void AfterACancelledRead_TheNextReadAnswers()
    {
        var sensor = new TRig().Sensor;
        var givenUp = new CancellationToken(canceled: true);
        var cancelled = async () => await sensor.ReadAsync(givenUp).WaitAsync(ReadDeadline);
        Assert.That(cancelled, Throws.InstanceOf<OperationCanceledException>());

        var next = async () => await sensor.ReadAsync(CancellationToken.None).WaitAsync(ReadDeadline);

        Assert.That(next, Throws.Nothing);
    }

    /// <summary>
    /// A health check answers within its deadline for the radar and the heat sensor, each once and in the contract's
    /// order, whatever each one's condition.
    /// </summary>
    [Test]
    public async Task Health_AnswersEachPartOnce_InTheContractsOrder()
    {
        var sensor = new TRig().Sensor;

        var health = await sensor.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckDeadline);

        Assert.That(health.Select(part => part.Part), Is.EqualTo(IPresenceSensor.Parts));
    }

    /// <summary>A health check whose caller has already given up checks nothing, and ends as a cancellation.</summary>
    [Test]
    public void AHealthCheckAlreadyCancelled_ChecksNothing()
    {
        var sensor = new TRig().Sensor;
        var givenUp = new CancellationToken(canceled: true);

        var check = async () => await sensor.CheckHealthAsync(givenUp).WaitAsync(CheckDeadline);

        Assert.That(check, Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A health check cancelled by its caller leaves the sensor checking: the next answers in time.</summary>
    [Test]
    public void AfterACancelledHealthCheck_TheNextOneAnswers()
    {
        var sensor = new TRig().Sensor;
        var givenUp = new CancellationToken(canceled: true);
        var cancelled = async () => await sensor.CheckHealthAsync(givenUp).WaitAsync(CheckDeadline);
        Assert.That(cancelled, Throws.InstanceOf<OperationCanceledException>());

        var next = async () => await sensor.CheckHealthAsync(CancellationToken.None).WaitAsync(CheckDeadline);

        Assert.That(next, Throws.Nothing);
    }

    /// <summary>
    /// The radar reaches 5 metres, the farthest Hi-Link declares the LD2410C senses, which the pretend radar and the
    /// real one both are.
    /// </summary>
    /// <seealso href="https://www.hlktech.net/index.php?id=1095">Hi-Link, the HLK-LD2410C's page: the farthest sensing distance can reach 5 meters</seealso>
    [Test]
    public void TheRadarsReach_IsFiveMetres() =>
        Assert.That(new TRig().Sensor.RadarReachMetres, Is.EqualTo(5.0));
}
