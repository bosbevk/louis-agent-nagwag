using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Movements.Hearing;

/// <summary>
/// Somebody who hears all that happens beside a chat, such as what says it on the screen. One call comes at a time,
/// and the next ask of the Eye waits for each, so it must be quick.
/// </summary>
internal interface IEventHearer
{
    /// <summary>Hears a notice of the listening, before a photo is thought of.</summary>
    void Hear(Notice notice);

    /// <summary>Hears how a photo by itself ended, once the camera was asked for it.</summary>
    void Hear(PhotoUse use);

    /// <summary>Hears that the listening ended by a fault of its own.</summary>
    void HearTheEnd();

    /// <summary>Hears that another Eye answers now, which ends the listening and the photos.</summary>
    void HearAnotherEye();
}
