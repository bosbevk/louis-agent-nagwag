using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Strip;

namespace Nagwag.Devices.Service.Frames.Strip;

/// <summary>
/// Tells once why photos come without their strip, however many do, and once that they have it again.
/// </summary>
internal sealed class StripLog(ILogger logger)
{
    private readonly Lock _gate = new();
    private readonly HashSet<StripMessage> _told = [];

    /// <summary>Tells this reason, in these words, unless it was told since a photo last had its strip.</summary>
    public void TellMissing(StripMessage reason, string line)
    {
        if (IsNews(reason))
            Write(LogLevel.Warning, line);
    }

    /// <summary>Tells that a photo has its strip again, if any was missed.</summary>
    public void TellPutOn()
    {
        if (ForgetReasons())
            Write(LogLevel.Information, MessageText.Template(StripMessage.WorksAgain));
    }

    /// <summary>Remembers this reason, and says whether it is a new one.</summary>
    private bool IsNews(StripMessage reason)
    {
        lock (_gate)
            return _told.Add(reason);
    }

    /// <summary>Forgets every reason told, and says whether there was one.</summary>
    private bool ForgetReasons()
    {
        lock (_gate)
        {
            var hadAny = _told.Count > 0;
            _told.Clear();
            return hadAny;
        }
    }

    /// <summary>Writes the line, and never throws.</summary>
    private void Write(LogLevel level, string line)
    {
        try
        {
            logger.Log(level, "{Strip}", line);
        }
        catch (Exception)
        {
            // A log that can't be written must not keep the photo from whoever asked for it.
        }
    }
}
