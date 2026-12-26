using System.Device.Gpio;
using Nagwag.Devices.Drivers.Gpio;
using Nagwag.Devices.Drivers.Presence.Hardware;
using NUnit.Framework.Constraints;

namespace Nagwag.Devices.Drivers.Tests.Gpio;

/// <summary>
/// The presence lines on the GPIO library's own controller, over a fake driver beneath it: each pin opened once, with
/// the pull-up alone, at its first read; every failure thrown as it is; and the pins let go when the lines are.
/// </summary>
public sealed class GpioLinesTests
{
    private const int HeatSensorPin = 23;
    private const int RadarPin = 24;

    /// <summary>
    /// Nothing is made or opened until the line is first read, and then its pin is opened with the pull-up and no
    /// other mode, so a cut wire reads high whatever a run before left set.
    /// </summary>
    [Test]
    public void TheFirstRead_OpensThePinWithThePullUpAlone()
    {
        var driver = new FakeGpioDriver();
        int made = 0;
        using var lines = new GpioLines(() =>
        {
            made++;
            return new GpioController(driver);
        });
        var line = lines.TakeLine(HeatSensorPin);
        int madeBeforeTheRead = made;
        int opensBeforeTheRead = driver.OpenCalls.Count;

        line.Read();

        Assert.Multiple(() =>
        {
            Assert.That(madeBeforeTheRead, Is.Zero, "no controller is made before the first read");
            Assert.That(opensBeforeTheRead, Is.Zero, "no pin is opened before the first read");
            Assert.That(made, Is.EqualTo(1));
            Assert.That(driver.OpenCalls, Is.EqualTo(new[] { HeatSensorPin }));
            Assert.That(driver.ModesSet, Is.EqualTo(new[] { (HeatSensorPin, PinMode.InputPullUp) }));
        });
    }

    /// <summary>A pin that is high reads true, and one that is low reads false.</summary>
    [Test]
    public void AHighPin_ReadsTrue_AndALowOneFalse()
    {
        var driver = new FakeGpioDriver();
        driver.SetLevel(HeatSensorPin, PinValue.High);
        driver.SetLevel(RadarPin, PinValue.Low);
        using var lines = LinesOn(driver);

        bool heatSensor = lines.TakeLine(HeatSensorPin).Read();
        bool radar = lines.TakeLine(RadarPin).Read();

        Assert.Multiple(() =>
        {
            Assert.That(heatSensor, Is.True);
            Assert.That(radar, Is.False);
        });
    }

    /// <summary>
    /// A pin that can't take the pull-up is refused, with the library's words for why, and never read; the next read
    /// is refused the same way, so no line is read without its pull.
    /// </summary>
    [Test]
    public void APinWithoutThePullUp_IsRefusedAndNeverRead()
    {
        var driver = new FakeGpioDriver { SupportsPullUp = false };
        using var lines = LinesOn(driver);
        var line = lines.TakeLine(HeatSensorPin);

        Assert.Multiple(() =>
        {
            Assert.That(() => line.Read(), Refused(), "the first read");
            Assert.That(() => line.Read(), Refused(), "the second read");
            Assert.That(driver.Reads, Is.Zero);
            Assert.That(driver.ModesSet, Is.Empty);
        });
    }

    /// <summary>An open that fails throws its own exception, and the next read opens the pin again and reads.</summary>
    [Test]
    public void AnOpenThatFails_IsThrown_AndTheNextReadTriesAgain()
    {
        var failure = new IOException();
        var driver = new FakeGpioDriver { OpenFailure = failure };
        driver.SetLevel(HeatSensorPin, PinValue.High);
        using var lines = LinesOn(driver);
        var line = lines.TakeLine(HeatSensorPin);

        var thrown = Assert.Throws<IOException>(() => line.Read());
        driver.OpenFailure = null;
        bool high = line.Read();

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.SameAs(failure));
            Assert.That(high, Is.True);
            Assert.That(driver.OpenCalls, Is.EqualTo(new[] { HeatSensorPin, HeatSensorPin }));
            Assert.That(driver.ModesSet, Is.EqualTo(new[] { (HeatSensorPin, PinMode.InputPullUp) }));
        });
    }

    /// <summary>A controller that can't be made throws its own exception, and the next read makes it again.</summary>
    [Test]
    public void AControllerThatCantBeMade_IsThrown_AndTheNextReadTriesAgain()
    {
        var failure = new PlatformNotSupportedException();
        var driver = new FakeGpioDriver();
        driver.SetLevel(HeatSensorPin, PinValue.High);
        int attempts = 0;
        using var lines = new GpioLines(() => ++attempts == 1 ? throw failure : new GpioController(driver));
        var line = lines.TakeLine(HeatSensorPin);

        var thrown = Assert.Throws<PlatformNotSupportedException>(() => line.Read());
        bool high = line.Read();

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.SameAs(failure));
            Assert.That(high, Is.True);
            Assert.That(attempts, Is.EqualTo(2));
        });
    }

    /// <summary>A read the driver can't make throws its own exception, never a false.</summary>
    [Test]
    public void AReadThatFails_IsThrownAsItIs()
    {
        var failure = new IOException();
        var driver = new FakeGpioDriver { ReadFailure = failure };
        using var lines = LinesOn(driver);
        var line = lines.TakeLine(HeatSensorPin);

        var thrown = Assert.Throws<IOException>(() => line.Read());

        Assert.That(thrown, Is.SameAs(failure));
    }

    /// <summary>Many reads open each pin once, and two lines share the one controller and its one driver.</summary>
    [Test]
    public void ManyReads_OpenEachPinOnce_OnOneSharedController()
    {
        var driver = new FakeGpioDriver();
        int made = 0;
        using var lines = new GpioLines(() =>
        {
            made++;
            return new GpioController(driver);
        });
        var heatSensor = lines.TakeLine(HeatSensorPin);
        var radar = lines.TakeLine(RadarPin);

        for (int read = 0; read < 3; read++)
        {
            heatSensor.Read();
            radar.Read();
        }

        Assert.Multiple(() =>
        {
            Assert.That(made, Is.EqualTo(1));
            Assert.That(driver.OpenCalls, Is.EqualTo(new[] { HeatSensorPin, RadarPin }));
            Assert.That(driver.Reads, Is.EqualTo(6));
        });
    }

    /// <summary>A pin already given is refused as an argument, while a new pin is given.</summary>
    [Test]
    public void APinAlreadyGiven_IsRefused()
    {
        using var lines = LinesOn(new FakeGpioDriver());
        lines.TakeLine(HeatSensorPin);

        Assert.Multiple(() =>
        {
            Assert.That(() => lines.TakeLine(HeatSensorPin),
                Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("pin"));
            Assert.That(lines.TakeLine(RadarPin), Is.InstanceOf<ISensorLine>());
        });
    }

    /// <summary>
    /// A pin no part of ours may use is refused as out of range, by its number. The first and the last usable one are
    /// given.
    /// </summary>
    [Test]
    public void APinThatIsntUsable_IsRefused([Values(-1, 0, 1, 28, 40)] int pin)
    {
        using var lines = LinesOn(new FakeGpioDriver());

        Assert.Multiple(() =>
        {
            Assert.That(() => lines.TakeLine(pin),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("pin")
                    .And.Property("ActualValue").EqualTo(pin));
            Assert.That(lines.TakeLine(2), Is.InstanceOf<ISensorLine>());
            Assert.That(lines.TakeLine(27), Is.InstanceOf<ISensorLine>());
        });
    }

    /// <summary>Disposing closes every open pin and the driver once, and a second dispose does nothing.</summary>
    [Test]
    public void Dispose_ClosesTheOpenPinsAndTheDriverOnce()
    {
        var driver = new FakeGpioDriver();
        var lines = LinesOn(driver);
        lines.TakeLine(HeatSensorPin).Read();
        lines.TakeLine(RadarPin).Read();

        lines.Dispose();
        lines.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(driver.Closed, Is.EquivalentTo(new[] { HeatSensorPin, RadarPin }));
            Assert.That(driver.Disposals, Is.EqualTo(1));
        });
    }

    /// <summary>A read after the lines are disposed is refused, and asks nothing of the driver.</summary>
    [Test]
    public void AReadAfterDispose_IsRefusedAndAsksNothing()
    {
        var driver = new FakeGpioDriver();
        var lines = LinesOn(driver);
        var line = lines.TakeLine(HeatSensorPin);
        line.Read();

        lines.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(() => line.Read(), Throws.TypeOf<ObjectDisposedException>());
            Assert.That(driver.OpenCalls, Is.EqualTo(new[] { HeatSensorPin }));
            Assert.That(driver.Reads, Is.EqualTo(1));
        });
    }

    /// <summary>The board's lines fill the lines' port, which the pretend lines fill too.</summary>
    [Test]
    public void TheBoardsLines_FillTheLinesPort()
    {
        using var lines = LinesOn(new FakeGpioDriver());

        Assert.That(lines, Is.InstanceOf<ISensorLines>());
    }

    /// <summary>A read refused, in the library's words, because the pin can't take the pull-up.</summary>
    private static IResolveConstraint Refused() =>
        Throws.InvalidOperationException.With.Message.Contains("does not support mode InputPullUp");

    /// <summary>Lines on the library's real controller, over this driver.</summary>
    private static GpioLines LinesOn(FakeGpioDriver driver) => new(() => new GpioController(driver));
}
