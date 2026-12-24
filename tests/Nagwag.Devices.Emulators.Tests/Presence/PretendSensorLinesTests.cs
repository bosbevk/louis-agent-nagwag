using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Emulators.Tests.Presence;

/// <summary>
/// The pretend lines keep the real lines' rules: a pin is given once, a pin that isn't usable is refused, a line reads
/// what a test set, and a read after the lines are gone throws and is counted.
/// </summary>
public sealed class PretendSensorLinesTests
{
    private const int HeatSensorPin = 23;
    private const int RadarPin = 24;

    /// <summary>A line taken on a pin reads what the test set on that pin's pretend line, and no other pin's.</summary>
    [Test]
    public void ATakenLine_ReadsWhatTheTestSetOnItsPin()
    {
        using var lines = new PretendSensorLines();
        lines.Line(HeatSensorPin).Set(true);
        var heatSensor = lines.TakeLine(HeatSensorPin);
        var radar = lines.TakeLine(RadarPin);

        Assert.Multiple(() =>
        {
            Assert.That(heatSensor.Read(), Is.True);
            Assert.That(radar.Read(), Is.False);
        });
    }

    /// <summary>A pin already given is refused, as the board's lines refuse it, and a free pin still goes.</summary>
    [Test]
    public void APinTakenTwice_IsRefused_AndAnotherPinStillGoes()
    {
        using var lines = new PretendSensorLines();
        lines.TakeLine(HeatSensorPin);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => lines.TakeLine(HeatSensorPin));
            Assert.DoesNotThrow(() => lines.TakeLine(RadarPin));
        });
    }

    /// <summary>
    /// A pin no part of ours may use is refused, as the board's lines refuse it. The first and the last usable one are
    /// given.
    /// </summary>
    [Test]
    public void APinThatIsntUsable_IsRefused([Values(-1, 0, 1, 28, 40)] int pin)
    {
        using var lines = new PretendSensorLines();

        Assert.Multiple(() =>
        {
            Assert.That(() => lines.TakeLine(pin),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("pin"));
            Assert.DoesNotThrow(() => lines.TakeLine(2));
            Assert.DoesNotThrow(() => lines.TakeLine(27));
        });
    }

    /// <summary>The lines remember which pins were given, in order, and a refused pin isn't among them.</summary>
    [Test]
    public void Taken_NamesTheGivenPinsInOrder_AndNotARefusedOne()
    {
        using var lines = new PretendSensorLines();
        lines.TakeLine(RadarPin);
        lines.TakeLine(HeatSensorPin);
        Assert.Throws<ArgumentException>(() => lines.TakeLine(RadarPin));
        Assert.Throws<ArgumentOutOfRangeException>(() => lines.TakeLine(-1));

        Assert.That(lines.Taken, Is.EqualTo(new[] { RadarPin, HeatSensorPin }));
    }

    /// <summary>A read after the lines are disposed throws, is counted, and a read before it was not.</summary>
    [Test]
    public void AReadAfterDisposal_Throws_AndIsCounted()
    {
        var lines = new PretendSensorLines();
        var line = lines.TakeLine(HeatSensorPin);
        line.Read();
        var countBefore = lines.ReadsAfterDisposal;

        lines.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(countBefore, Is.Zero);
            Assert.Throws<ObjectDisposedException>(() => line.Read());
            Assert.That(lines.ReadsAfterDisposal, Is.EqualTo(1));
        });
    }

    /// <summary>Disposing counts each call, and a second one changes nothing else.</summary>
    [Test]
    public void Disposals_CountEachCall()
    {
        var lines = new PretendSensorLines();
        var before = lines.Disposals;

        lines.Dispose();
        lines.Dispose();

        Assert.That((before, lines.Disposals), Is.EqualTo((0, 2)));
    }
}
