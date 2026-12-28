using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Service.Settings.Bench;

namespace Nagwag.Devices.Service.Gate.Actions;

/// <summary>
/// The bench's switch that lets a caller take a picture while the camera watches, as it stands for this device. It is
/// on unless its setting says otherwise, beside the pretend event flow and with no real motor; in every other case it
/// is off, and says why.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed record PictureSwitch
{
    /// <summary>A switch that stands like this, which only its setting and the device's parts decide.</summary>
    private PictureSwitch(SwitchState state) => State = state;

    /// <summary>Whether it is in force and, when it isn't, why not.</summary>
    public SwitchState State { get; }

    /// <summary>Whether a caller may take a picture while the camera watches.</summary>
    public bool IsOn => State == SwitchState.On;

    /// <summary>The switch as these settings write it, on a device with this event flow and these motors.</summary>
    public static PictureSwitch ReadFrom(IConfiguration configuration, bool flowIsPretend, bool hasARealMotor)
    {
        if (!bool.TryParse(BenchOptions.ReadFrom(configuration).PicturesInWatching, out var isTurnedOn))
            return new PictureSwitch(SwitchState.OffUnreadable);
        if (!isTurnedOn)
            return new PictureSwitch(SwitchState.Off);
        if (hasARealMotor)
            return new PictureSwitch(SwitchState.OffWithAMotor);

        return new PictureSwitch(flowIsPretend ? SwitchState.On : SwitchState.OffBesideThisFlow);
    }
}
