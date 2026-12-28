using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns;

/// <summary>What the person is told for each way in which a photo the AI wanted doesn't come.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
internal static class Troubles
{
    /// <summary>Why nobody could look when the camera wasn't asked.</summary>
    public static NoLook NoLookFor(PhotoHold hold) => hold switch
    {
        PhotoHold.RealCamera => NoLook.RealCamera,
        PhotoHold.NoTurn => NoLook.CameraBusy,
        _ => NoLook.EyeAway
    };

    /// <summary>Why nobody could look when the photo failed, by whether the camera had been asked by then.</summary>
    public static NoLook NoLookFor(PhotoFailure why, bool wasAsked) => (why, wasAsked) switch
    {
        (PhotoFailure.Refused, _) => NoLook.Refused,
        // It was at another still the whole time this one waited, so none of its own was made.
        (PhotoFailure.CameraBusy, _) => NoLook.CameraBusy,
        (PhotoFailure.TimedOut, false) => NoLook.CameraBusy,
        (_, false) => NoLook.EyeAway,
        _ => NoLook.NoPhoto
    };
}
