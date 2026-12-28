using LouisAgent.Abstractions.Logging;
using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Messages.HearingLog;
using Nagwag.Packs.Watch.Messages.HearingLog.Holes;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Movements.Hearing;

/// <summary>
/// The one place all that happens beside a chat goes through, one thing at a time and in its order, whichever thread
/// brings it. A hearer's fault costs that hearer that one thing, and nobody else anything.
/// </summary>
/// <param name="hearers">Who hears it, each in turn.</param>
/// <param name="log">Where a fault is written down, by its kind alone.</param>
internal sealed class HeardEvents(IReadOnlyList<IEventHearer> hearers, ILogger log)
{
    private readonly Lock _turn = new();

    /// <summary>Tells a notice.</summary>
    public void Hear(Notice notice) => TellEach(hearer => hearer.Hear(notice));

    /// <summary>Tells how a photo by itself ended.</summary>
    public void Hear(PhotoUse use) => TellEach(hearer => hearer.Hear(use));

    /// <summary>Tells that the listening ended by a fault of its own.</summary>
    public void HearTheEnd() => TellEach(hearer => hearer.HearTheEnd());

    /// <summary>Tells that another Eye answers now.</summary>
    public void HearAnotherEye() => TellEach(hearer => hearer.HearAnotherEye());

    /// <summary>Tells each hearer, with nothing else told in between.</summary>
    private void TellEach(Action<IEventHearer> tell)
    {
        lock (_turn)
        {
            foreach (var hearer in hearers)
                Tell(hearer, tell);
        }
    }

    /// <summary>Tells one, and takes whatever goes wrong with it.</summary>
    private void Tell(IEventHearer hearer, Action<IEventHearer> tell)
    {
        try
        {
            tell(hearer);
        }
        catch (Exception fault)
        {
            Write(fault);
        }
    }

    /// <summary>Writes the fault down. A log that can't take it stops nothing either.</summary>
    private void Write(Exception fault)
    {
        try
        {
            var kind = new HearingFaultHoles(fault.GetType().Name);
            log.Log(LogLevel.Information, HearingLogMessage.Lost, kind);
        }
        catch (Exception)
        {
            // The log is the only one to tell, and just couldn't be told.
        }
    }
}
