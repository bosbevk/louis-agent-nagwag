using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Service.Camera.Pace;

/// <summary>
/// How often all callers together may have a picture of a camera that its heat has slowed, so whoever keeps asking
/// doesn't take the picture of somebody who moves. After a movement it steps back, and only the camera's own rest
/// between two photos holds.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class CallersPace(IReportsWarmth? camera, TimeProvider clock)
{
    private readonly Lock _gate = new();
    private long? _stillEndedAt;
    private long? _quickenedAt;
    private Task<WarmthReply>? _asked;

    /// <summary>From the end of one caller's picture to the next, on a slowed camera while nothing moves.</summary>
    public static TimeSpan Usual { get; } = TimeSpan.FromMinutes(1);

    /// <summary>The pace after a movement, which is the camera's own rest and no limit of this type's.</summary>
    public static TimeSpan AfterAMovement => HeatLimits.RestBetweenSlowedPhotos;

    /// <summary>How long callers get their pictures quicker, from the newest moment of a movement.</summary>
    public static TimeSpan QuickFor { get; } = TimeSpan.FromMinutes(10);

    /// <summary>
    /// How long the camera may take to say how warm it is. It is asked while the camera is held, so it is short: a
    /// caller who first waited for a borrowed camera still gets every picture that comes within the eleven seconds a
    /// program waits, though a camera that fails after that wait may tell it too late.
    /// </summary>
    public static TimeSpan WarmthDeadline { get; } = TimeSpan.FromMilliseconds(250);

    /// <summary>
    /// Hears that a movement begins, or that its picture is due. Called before anybody can read of it, so nobody who
    /// asks because of it is held back for a minute.
    /// </summary>
    public void Quicken()
    {
        lock (_gate) _quickenedAt = clock.GetTimestamp();
    }

    /// <summary>Hears that a caller's picture has ended, a failed one or one that was cut off too.</summary>
    public void NoteStillEnded()
    {
        lock (_gate) _stillEndedAt = clock.GetTimestamp();
    }

    /// <summary>
    /// How long callers must wait, or nothing when one may ask the camera now. A camera that can't say how warm it is
    /// holds nobody back here, since its driver keeps its own limits.
    /// </summary>
    public async Task<CallersWait?> FindWaitAsync()
    {
        if (WaitOnASlowedCamera() is null || !await IsSlowedAsync()) return null;

        // Looked at again, since a movement may have begun while the camera was asked.
        return WaitOnASlowedCamera();
    }

    /// <summary>
    /// How long callers must wait for a camera that rests this long yet, beside the pace that holds for them when its
    /// rest is over.
    /// </summary>
    public CallersWait WaitOf(TimeSpan restLeft)
    {
        lock (_gate)
        {
            if (FindQuickLeft() > restLeft) return new CallersWait(restLeft, AfterAMovement);

            // The minute holds again by then, so whoever came back after the rest alone could be sent away once more.
            var minuteLeft = FindMinuteLeft();
            return new CallersWait(minuteLeft > restLeft ? minuteLeft : restLeft, Usual);
        }
    }

    /// <summary>What is left of the minute since the last caller's picture, on a camera that is slowed.</summary>
    private CallersWait? WaitOnASlowedCamera()
    {
        lock (_gate)
        {
            if (FindQuickLeft() > TimeSpan.Zero) return null;

            var left = FindMinuteLeft();
            return left > TimeSpan.Zero ? new CallersWait(left, Usual) : null;
        }
    }

    /// <summary>How long callers still get their pictures quicker, and zero or less when they don't.</summary>
    private TimeSpan FindQuickLeft()
    {
        lock (_gate) return _quickenedAt is { } at ? QuickFor - clock.GetElapsedTime(at) : TimeSpan.Zero;
    }

    /// <summary>What is left of the minute, whether or not it holds now, and zero or less when it is over.</summary>
    private TimeSpan FindMinuteLeft()
    {
        lock (_gate) return _stillEndedAt is { } at ? Usual - clock.GetElapsedTime(at) : TimeSpan.Zero;
    }

    /// <summary>Whether the heat slows the camera now. No answer in time, or a failed one, is no yes.</summary>
    private async Task<bool> IsSlowedAsync()
    {
        if (AskHowWarm() is not { } asked) return false;

        try
        {
            var warmth = await asked.WaitAsync(WarmthDeadline, clock);
            return warmth.Camera?.Stage is WarmthStage.Slowed;
        }
        catch (Exception)
        {
            // Whatever went wrong there, the driver is asked next, and it knows its own heat.
            return false;
        }
    }

    /// <summary>
    /// Asks the camera how warm it is, on a thread of its own, or nothing where it can't tell or still owes an answer:
    /// one that hangs costs one thread and one wait, however often callers come.
    /// </summary>
    private Task<WarmthReply>? AskHowWarm()
    {
        if (camera is null) return null;

        lock (_gate)
        {
            if (_asked is { IsCompleted: false }) return null;

            _asked = Task.Run(camera.ReadWarmth);
            return _asked;
        }
    }
}
