using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Emulators.Tests.Presence;

/// <summary>
/// The pretend presence sensor senses nothing until a test says what it senses, then answers just that.
/// </summary>
public class PretendPresenceSensorTests
{
    /// <summary>A sensor no test has set: the radar sees nothing, at 0 metres, and nothing is warm.</summary>
    [Test]
    public async Task AtFirst_NothingIsSensed()
    {
        var reading = await new PretendPresenceSensor().ReadAsync(CancellationToken.None);

        Assert.That(reading, Is.EqualTo(new PresenceReading(new RadarReading(false, 0), new HeatReading(false))));
    }

    /// <summary>A reading a test set is the reading read.</summary>
    [Test]
    public async Task AReadingSensed_IsTheReadingRead()
    {
        var sensor = new PretendPresenceSensor();
        var someone = new PresenceReading(new RadarReading(true, 3.5), new HeatReading(true));

        sensor.Sense(someone);
        var reading = await sensor.ReadAsync(CancellationToken.None);

        Assert.That(reading, Is.EqualTo(someone));
    }

    /// <summary>A read whose caller has already given up answers nothing.</summary>
    [Test]
    public void AReadAlreadyCancelled_Throws() =>
        Assert.That(async () => await new PretendPresenceSensor().ReadAsync(new CancellationToken(canceled: true)),
            Throws.InstanceOf<OperationCanceledException>());
}
