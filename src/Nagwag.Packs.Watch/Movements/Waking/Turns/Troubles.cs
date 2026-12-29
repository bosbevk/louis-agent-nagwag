using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Photos.Failures;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns;

/// <summary>What the person is told for each way in which a photo the AI wanted doesn't come.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
internal static class Troubles
{
    /// <summary>Why nobody could look when the camera wasn't asked.</summary>
    public static NoLook NoLookFor(PhotoHold hold) => hold switch
    {
        PhotoHold.NoTurn => NoLook.CameraBusy,
        _ => NoLook.EyeAway
    };

    /// <summary>Why nobody could look when the photo failed, by whether the camera had been asked by then.</summary>
    public static NoLook NoLookFor(PhotoFailedException failure, bool wasAsked) => (failure.Why, wasAsked) switch
    {
        (PhotoFailure.Refused, _) => NoLook.Refused,
        // It was at another still the whole time this one waited, so none of its own was made.
        (PhotoFailure.CameraBusy, _) => NoLook.CameraBusy,
        (PhotoFailure.EyeLost, false) => NoLook.EyeAway,
        // The line broke or hung, which says nothing of the camera: one that can't take a photo says so itself.
        (PhotoFailure.EyeLost or PhotoFailure.TimedOut, _) =>
            failure.WasTaken ? NoLook.PhotoLost : NoLook.NoAnswer,
        (_, false) => NoLook.EyeAway,
        _ => NoLook.NoPhoto
    };

    /// <summary>
    /// Whether it failed before there was a photo, which cost nothing at a model, and which a look later may mend.
    /// </summary>
    public static bool IsOfThePhoto(NoLook why) => why is NoLook.EyeAway or NoLook.NoAnswer or NoLook.PhotoLost
        or NoLook.NoPhoto or NoLook.CameraBusy;

    /// <summary>
    /// Why the person reads the program's words and not the AI's; none when they read the AI's. Of a photo nobody read
    /// the AI's words are never shown, whatever it wrote.
    /// </summary>
    /// <param name="end">What the turn's tools left.</param>
    /// <param name="isAnEnd">Whether the AI ended the turn with something for the person.</param>
    /// <param name="canLook">Whether a photo may go to a model that reads it.</param>
    public static NoLook? WhyNoWords(TurnEnd end, bool isAnEnd, bool canLook)
    {
        if (end.Trouble is { } trouble) return trouble;
        if (!isAnEnd) return NoLook.AiFailed;
        if (end.Reading is not null) return null;

        return canLook ? NoLook.AiFailed : NoLook.CannotLook;
    }

    /// <summary>
    /// Whether a look that failed for this is one it goes on trying. Not once it has stopped, with the day's most or
    /// the credit used up, or with no model to look with, and a person who is busy kept it from nothing it can't see.
    /// </summary>
    public static bool IsTriedAgain(NoLook why) =>
        why is not (NoLook.DayFull or NoLook.NoCredit or NoLook.CannotLook or NoLook.PersonBusy);

    /// <summary>Why nobody could say what moved when the photo came and its reading didn't.</summary>
    public static NoLook NoReadingFor(ReadingFailure why) => why switch
    {
        ReadingFailure.NotTheForm => NoLook.AnswerNotTheForm,
        ReadingFailure.CutShort => NoLook.AnswerCutShort,
        ReadingFailure.Refused => NoLook.AnswerRefused,
        ReadingFailure.TimedOut => NoLook.ReaderTooSlow,
        _ => NoLook.NotRead
    };
}
