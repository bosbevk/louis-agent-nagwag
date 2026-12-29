using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.HealthTool.Looking;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Packs.Watch.Movements.Waking.Missing;

/// <summary>What the AI hears of how the looks went: our own sentences, never a word of the Eye or a model.</summary>
internal static class LookingWords
{
    /// <summary>The time of day with its seconds, since looks may be a few seconds apart.</summary>
    private const string ToTheSecond = "HH:mm:ss";

    /// <summary>When a look last worked, whether the newest failed and why, and whether it goes on trying.</summary>
    public static string Tell(LookingState looking, TimeProvider clock)
    {
        var saw = looking.SawAt is { } sawAt
            ? MessageText.Format(LookingMessage.Saw, new LookedAtHoles(LocalTimes.Write(sawAt, clock, ToTheSecond)))
            : MessageText.Format(LookingMessage.SawNothingYet);
        if (looking is not { FailedAt: { } failedAt, Why: { } why }) return saw;

        var failed = new LookFailedHoles(LocalTimes.Write(failedAt, clock, ToTheSecond),
            MessageText.Template(ReasonFor(why)));
        return string.Join('\n', saw, MessageText.Format(LookingMessage.Failed, failed),
            MessageText.Format(looking.TriesAgain ? LookingMessage.TriesAgain : LookingMessage.Waits));
    }

    /// <summary>Our words for why a look failed.</summary>
    private static LookingReasonMessage ReasonFor(NoLook why) => why switch
    {
        NoLook.EyeAway => LookingReasonMessage.EyeAway,
        NoLook.NoAnswer => LookingReasonMessage.NoAnswer,
        NoLook.PhotoLost => LookingReasonMessage.PhotoLost,
        NoLook.NoPhoto => LookingReasonMessage.NoPhoto,
        NoLook.CameraBusy => LookingReasonMessage.CameraBusy,
        NoLook.Refused => LookingReasonMessage.Refused,
        NoLook.CannotLook => LookingReasonMessage.CannotLook,
        NoLook.NotRead or NoLook.AnswerNotTheForm or NoLook.AnswerCutShort or NoLook.AnswerRefused
            => LookingReasonMessage.NotRead,
        NoLook.ReaderTooSlow => LookingReasonMessage.TooSlow,
        NoLook.PersonBusy => LookingReasonMessage.PersonBusy,
        NoLook.DayFull => LookingReasonMessage.DayFull,
        NoLook.NoCredit => LookingReasonMessage.NoCredit,
        _ => LookingReasonMessage.AiFailed
    };
}
