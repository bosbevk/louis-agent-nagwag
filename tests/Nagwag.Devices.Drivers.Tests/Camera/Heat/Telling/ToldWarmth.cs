using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;
using Nagwag.Devices.Drivers.Tests.Clocks;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Telling;

/// <summary>
/// The camera's heat with nobody at it but the test, which takes its photos, looks at its power and asks what a person
/// is told of it.
/// </summary>
internal sealed class ToldWarmth
{
    private SteadyPi? _pi;

    /// <summary>A heat nobody has told anything yet.</summary>
    public ToldWarmth() => Heat = new CameraHeat(HeatLimits.Highest, Clock);

    /// <summary>The clock everything here is on.</summary>
    public SteppedClock Clock { get; } = new();

    /// <summary>The heat under test.</summary>
    public CameraHeat Heat { get; }

    /// <summary>The Pi beside it, which is there only for <see cref="BesideACoolPi"/>.</summary>
    public SteadyPi Pi => _pi ?? throw new InvalidOperationException();

    /// <summary>What the heat lets the camera do now, as it is told.</summary>
    public CameraHeatReply? Camera => Heat.ReadWarmth().Camera;

    /// <summary>What is told of the Pi's chip now.</summary>
    public Chip PiChip => ChipOf(Heat.ReadWarmth(), Thermometer.PiChip);

    /// <summary>What is told of the camera's chip now.</summary>
    public Chip CameraChip => ChipOf(Heat.ReadWarmth(), Thermometer.CameraChip);

    /// <summary>A heat beside a Pi that has just been read at 40 °C, and is from now on every 10 seconds.</summary>
    public static ToldWarmth BesideACoolPi()
    {
        var told = new ToldWarmth();
        told._pi = new SteadyPi(told.Heat, told.Clock);
        return told;
    }

    /// <summary>What this says of one chip: its number and how old that is, or why there is none.</summary>
    public static Chip ChipOf(WarmthReply warmth, Thermometer of)
    {
        var told = warmth.Temperatures.Single(one => one.Of == of);
        return new Chip(told.Celsius.Value, warmth.AnsweredAtUtc - told.ReadAtUtc, told.Missing);
    }

    /// <summary>Takes one photo that is over at once and says this, or comes without a number.</summary>
    public void TakePhoto(double? celsius)
    {
        Heat.BeginProgram();
        Heat.JudgeCamera(celsius);
        Heat.EndProgram();
    }

    /// <summary>Takes one photo that fails at once, and said this first, or nothing.</summary>
    public void FailAPhoto(double? celsius)
    {
        Heat.BeginProgram();
        Heat.JudgeFailedPhoto(celsius, hadTheCamera: true);
        Heat.EndProgram();
    }

    /// <summary>Looks at the camera's power once and finds this, with no program of the camera there.</summary>
    public void Look(CameraPowerStatus power) => Heat.TakeLook(Heat.BeginLook(), power, holdsAChild: false);

    /// <summary>Lets 32 seconds go by, with a look at 10, 20 and 30 of them that can't read the switch.</summary>
    public void LetTheSwitchGoUnread()
    {
        for (var look = 0; look < 3; look++)
        {
            Clock.Advance(TimeSpan.FromSeconds(10));
            Look(CameraPowerStatus.NotKnown);
        }

        Clock.Advance(TimeSpan.FromSeconds(2));
    }

    /// <summary>One chip as it is told.</summary>
    public sealed record Chip(double? Celsius, TimeSpan? Age, MissingTemperature? Missing);
}
