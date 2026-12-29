using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.Logging;

namespace Nagwag.Packs.Watch.Movements.Waking;

/// <summary>
/// Writes what came of each time the AI was woken, or should have been, as one line. None is a warning, since a warning
/// would land on the person's screen, and a log that can't take a line costs that line alone.
/// </summary>
internal sealed class AwakeLog(ILogger log)
{
    /// <summary>Writes how a turn ended that ran to its end.</summary>
    public void Write(DateTimeOffset movementAt, AwakeLogMessage outcome)
    {
        var woken = new AwakeHoles(UtcLogTime.Write(movementAt), MessageText.Template(outcome));
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.Woken, woken));
    }

    /// <summary>Writes that the person got a short line that the watching goes on, by its kind and time.</summary>
    public void Write(DateTimeOffset at, SignKind kind)
    {
        var message = kind is SignKind.StillLooking ? AwakeLogMessage.StillLooking : AwakeLogMessage.SensorsQuiet;
        var sign = new AwakeHoles(UtcLogTime.Write(at), MessageText.Template(message));
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.Sign, sign));
    }

    /// <summary>Writes why nobody could say what moved.</summary>
    public void Write(DateTimeOffset movementAt, NoLook why)
    {
        var unseen = new AwakeHoles(UtcLogTime.Write(movementAt), why.Wire());
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.NotSeen, unseen));
    }

    /// <summary>Writes a fault by its kind alone, since its words may hold anything.</summary>
    public void WriteFault(DateTimeOffset movementAt, Exception fault)
    {
        var lost = new AwakeFaultHoles(UtcLogTime.Write(movementAt), fault.GetType().Name);
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.Fault, lost));
    }

    /// <summary>Writes that a closer look's cut failed, by the fault's name alone; nothing when none did.</summary>
    public void WriteCutFault(DateTimeOffset movementAt, string? fault)
    {
        if (fault is null) return;

        var failed = new AwakeFaultHoles(UtcLogTime.Write(movementAt), fault);
        Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.CutFailed, failed));
    }

    /// <summary>Writes that another Eye ended it all.</summary>
    public void WriteAnotherEye() => Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.AnotherEye));

    /// <summary>Writes something, and takes whatever goes wrong with that.</summary>
    private static void Guard(Action write)
    {
        try
        {
            write();
        }
        catch (Exception)
        {
            // The log is the only one to tell, and just couldn't be told.
        }
    }
}
