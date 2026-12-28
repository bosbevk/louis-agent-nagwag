using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Packs.Watch.Photos.Asking;

/// <summary>
/// Whether one photo is asked for again after an answer of the Eye's, and when. It alone counts the photo's stills and
/// its waits, so one is made for each photo.
/// </summary>
internal sealed class AskingAgain(TimeProvider clock)
{
    /// <summary>The most pictures the camera is at for one photo.</summary>
    private const int MostStills = 2;

    /// <summary>The most waits one photo has, the asks while the camera is busy together being one.</summary>
    private const int MostWaits = 2;

    /// <summary>The longest wait for a camera that is resting. A longer one stands as the Eye's no.</summary>
    private static readonly TimeSpan LongestRest = TimeSpan.FromSeconds(10);

    /// <summary>The longest a busy camera is waited for, in all, and how often it is asked meanwhile.</summary>
    private static readonly TimeSpan LongestBusy = TimeSpan.FromSeconds(11);

    private static readonly TimeSpan AskBusyEvery = TimeSpan.FromSeconds(1);

    private int _stills;
    private int _waits;
    private bool _hasWaitedForRest;
    private long? _busySince;
    private ToolRefusal? _last;

    /// <summary>Whether the Eye refused without taking anything, by the code beside its words.</summary>
    public static bool TookNoStill(CallToolResult answer) =>
        TakenPicture.CodeOf(answer) is ToolRefusal.TooSoon or ToolRefusal.CameraBusy;

    /// <summary>How long to wait before the next ask: none when this answer stands, zero to ask at once.</summary>
    public TimeSpan? WaitAfter(CallToolResult answer)
    {
        var code = TakenPicture.CodeOf(answer);
        var isStillBusy = _last is ToolRefusal.CameraBusy;
        _last = code;
        return code switch
        {
            ToolRefusal.StateChanged => WaitAfterACutOff(),
            ToolRefusal.TooSoon => WaitForRest(RefusalNote.FindSecondsIn(answer.Meta)),
            ToolRefusal.CameraBusy => isStillBusy ? GoOnWaitingWhileBusy() : BeginWaitingWhileBusy(),
            _ => null
        };
    }

    /// <summary>A still that was cut off is made once more, and that one may wait for each reason anew.</summary>
    private TimeSpan? WaitAfterACutOff()
    {
        _hasWaitedForRest = false;
        _busySince = null;
        return ++_stills < MostStills ? TimeSpan.Zero : null;
    }

    /// <summary>The seconds the Eye named, once before each still.</summary>
    private TimeSpan? WaitForRest(int? seconds)
    {
        if (seconds is not { } known || TimeSpan.FromSeconds(known) > LongestRest) return null;
        if (_hasWaitedForRest || _waits == MostWaits) return null;

        _hasWaitedForRest = true;
        _waits++;
        return TimeSpan.FromSeconds(known);
    }

    /// <summary>The first of the short waits for a busy camera, once before each still.</summary>
    private TimeSpan? BeginWaitingWhileBusy()
    {
        if (_busySince is not null || _waits == MostWaits) return null;

        _busySince = clock.GetTimestamp();
        _waits++;
        return AskBusyEvery;
    }

    /// <summary>Another of them, unless the ask after it would come too late.</summary>
    private TimeSpan? GoOnWaitingWhileBusy() =>
        _busySince is { } since && clock.GetElapsedTime(since) + AskBusyEvery <= LongestBusy ? AskBusyEvery : null;
}
