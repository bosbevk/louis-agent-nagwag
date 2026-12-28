using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Measuring;

namespace Nagwag.Devices.Service.Tests.Camera.Pace;

/// <summary>A camera that says it is as warm as a test shows it, or that answers in a way of the test's own.</summary>
internal sealed class ShownWarmth(WarmthStage stage) : IReportsWarmth
{
    private int _asked;

    /// <summary>What the heat lets the camera do.</summary>
    public WarmthStage Stage { get; set; } = stage;

    /// <summary>Run before each answer, which it can hold or fail.</summary>
    public Action BeforeAnswering { get; set; } = () => { };

    /// <summary>How often it was asked.</summary>
    public int Asked => Volatile.Read(ref _asked);

    /// <inheritdoc />
    public WarmthReply ReadWarmth()
    {
        Interlocked.Increment(ref _asked);
        BeforeAnswering();

        PartReason? reason = Stage is WarmthStage.Normal ? null : PartReason.Overheated;
        var pi = Unread(Thermometer.PiChip, new LimitsReply(warmFrom: 70, stopFrom: 75, coolUnder: 65));
        var chip = Unread(Thermometer.CameraChip, new LimitsReply(warmFrom: 48, stopFrom: 50, coolUnder: 45));
        var camera = new CameraHeatReply(Stage, reason, LastStop: null, SeesTheCameraOff: true);
        return new WarmthReply(DateTimeOffset.UnixEpoch, [pi, chip], camera);
    }

    /// <summary>A thermometer whose number doesn't matter here.</summary>
    private static TemperatureReply Unread(Thermometer of, LimitsReply limits) =>
        new(of, new MeasurementReply(false, null), readAtUtc: null, MissingTemperature.Unreadable, limits);
}
