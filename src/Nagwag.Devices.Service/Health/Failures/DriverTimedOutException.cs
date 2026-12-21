using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Messages.TimedOut;
using Nagwag.Devices.Service.Messages.TimedOut.Holes;

namespace Nagwag.Devices.Service.Health.Failures;

/// <summary>
/// A call to a driver didn't answer within the deadline the service gave it, or was refused because an earlier call to
/// the same parts still runs past its own. Either way the parts it names couldn't be reached in time.
/// </summary>
public sealed class DriverTimedOutException : TimeoutException
{
    /// <summary>A call to these parts that missed this deadline.</summary>
    public DriverTimedOutException(IReadOnlyList<DevicePart> parts, TimeSpan deadline)
        : base(TimedOutText(parts, deadline)) =>
        Parts = parts;

    /// <summary>A call to these parts refused, since an earlier call to them still runs past its deadline.</summary>
    public DriverTimedOutException(IReadOnlyList<DevicePart> parts)
        : base(RefusedText(parts)) =>
        Parts = parts;

    /// <summary>The parts the call was for.</summary>
    public IReadOnlyList<DevicePart> Parts { get; }

    /// <summary>The words of a call that missed its deadline.</summary>
    private static string TimedOutText(IReadOnlyList<DevicePart> parts, TimeSpan deadline)
    {
        var timedOut = new CallTimedOutHoles(HealthLines.Named(parts), deadline);
        return MessageText.Format(TimedOutMessage.CallTimedOut, timedOut);
    }

    /// <summary>The words of a call refused while an earlier one is overdue.</summary>
    private static string RefusedText(IReadOnlyList<DevicePart> parts)
    {
        var refused = new CallRefusedWhileOverdueHoles(HealthLines.Named(parts));
        return MessageText.Format(TimedOutMessage.CallRefusedWhileOverdue, refused);
    }
}
