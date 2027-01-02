using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Contract.Camera.Open;

/// <summary>What every camera that is held open keeps to, stated in code, so no setting reaches it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public static class OpenCameraLimits
{
    /// <summary>
    /// How long a hold lasts after its owner last said that it still wants it, so an owner that is stuck never keeps
    /// the camera open.
    /// </summary>
    public static TimeSpan LongestWithoutAWord { get; } = TimeSpan.FromSeconds(5);

    /// <summary>How long letting go waits for the camera's program to be gone, longer than that may take.</summary>
    public static TimeSpan LongestClosing { get; } = TimeSpan.FromSeconds(7);

    /// <summary>
    /// How long the camera isn't opened again after its last hold ended, for whatever reason, counted from when its
    /// program was gone. It is 5 seconds by Louis's decision of 1 January 2027, so that somebody who comes soon after
    /// the last one gets photos every half second. How long it rests after a failure is a rule of the driver's own.
    /// </summary>
    public static TimeSpan RestAfterAHold { get; } = TimeSpan.FromSeconds(5);

    /// <summary>The most pictures that wait for whoever reads them; the oldest goes first.</summary>
    public static int MostWaiting => 10;

    /// <summary>
    /// How long a camera held until this moment goes on with no other word: until then, and never longer than an owner
    /// may be silent. Zero or less means that the moment has come.
    /// </summary>
    public static TimeSpan FindLongestUntil(SteadyMoment until, TimeProvider clock)
    {
        var left = until.FindTimeLeft(clock);
        return left < LongestWithoutAWord ? left : LongestWithoutAWord;
    }
}
