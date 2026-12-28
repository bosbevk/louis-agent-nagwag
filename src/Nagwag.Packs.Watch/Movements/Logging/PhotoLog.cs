using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Messages.PhotoLog;
using Nagwag.Packs.Watch.Messages.PhotoLog.Holes;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Noticing.Logging;

namespace Nagwag.Packs.Watch.Movements.Logging;

/// <summary>
/// Writes what became of each photo by itself as one line of the log. None is a warning, since a warning would land on
/// the person's screen in the middle of a chat.
/// </summary>
internal sealed class PhotoLog(ILogger log)
{
    /// <summary>Writes how a photo ended that the camera was asked for.</summary>
    public void Write(PhotoUse use) => Write(use.MovementAt, use.End switch
    {
        PhotoEnd.Opened => PhotoLogMessage.Opened,
        PhotoEnd.DidntArrive => PhotoLogMessage.DidntArrive,
        PhotoEnd.Refused => PhotoLogMessage.Refused,
        PhotoEnd.CutOff => PhotoLogMessage.CutOff,
        PhotoEnd.CouldntOpen => PhotoLogMessage.CouldntOpen,
        _ => throw new ArgumentOutOfRangeException(nameof(use), use.End, null)
    });

    /// <summary>Writes why the camera wasn't asked for the photo of this movement.</summary>
    public void Write(DateTimeOffset movementAt, PhotoHold hold)
    {
        // That one is about the whole chat, and not about one photo.
        if (hold is PhotoHold.AnotherEye)
        {
            log.Log(LogLevel.Information, PhotoLogMessage.AnotherEye);
            return;
        }

        Write(movementAt, hold switch
        {
            PhotoHold.NoScreen => PhotoLogMessage.NoScreen,
            PhotoHold.NoTurn => PhotoLogMessage.NoTurn,
            PhotoHold.EyeLost => PhotoLogMessage.EyeLost,
            PhotoHold.HealthUnread => PhotoLogMessage.HealthUnread,
            PhotoHold.OpeningUnread => PhotoLogMessage.OpeningUnread,
            PhotoHold.RealCamera => PhotoLogMessage.RealCamera,
            PhotoHold.NoEvent => PhotoLogMessage.NoEvent,
            PhotoHold.UsedEvent => PhotoLogMessage.UsedEvent,
            PhotoHold.Quiet => PhotoLogMessage.Quiet,
            _ => throw new ArgumentOutOfRangeException(nameof(hold), hold, null)
        });
    }

    /// <summary>
    /// Writes that a fault of our own lost this photo. Only its kind is kept, since its words may name a file.
    /// </summary>
    public void WriteFault(DateTimeOffset movementAt, Exception fault)
    {
        var lost = new PhotoFaultHoles(UtcLogTime.Write(movementAt), fault.GetType().Name);
        log.Log(LogLevel.Information, PhotoLogMessage.PhotoFault, lost);
    }

    /// <summary>Writes the line for one photo, with this as what became of it.</summary>
    private void Write(DateTimeOffset movementAt, PhotoLogMessage outcome)
    {
        var photo = new PhotoHoles(UtcLogTime.Write(movementAt), MessageText.Template(outcome));
        log.Log(LogLevel.Information, PhotoLogMessage.Photo, photo);
    }
}
