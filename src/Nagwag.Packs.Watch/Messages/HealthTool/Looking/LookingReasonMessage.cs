using System.ComponentModel;

namespace Nagwag.Packs.Watch.Messages.HealthTool.Looking;

/// <summary>Why a look failed, as the AI reads it inside a sentence.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum LookingReasonMessage
{
    [Description("the Eye couldn't be reached")]
    EyeAway,

    [Description("the photo got lost on the way, which says nothing against the camera")]
    PhotoLost,

    [Description("the Eye gave no answer when asked for a photo, which says nothing against the camera")]
    NoAnswer,

    [Description("the camera was asked, and what came was no photo")]
    NoPhoto,

    [Description("the camera was busy with another photo")]
    CameraBusy,

    [Description("the Eye said no to a photo")]
    Refused,

    [Description("no photo may go to a model that could read it")]
    CannotLook,

    [Description("the photo came, but the model that reads photos gave no reading of it")]
    NotRead,

    [Description("the photo came, but the model that reads photos took too long")]
    TooSlow,

    [Description("the person was busy in the chat")]
    PersonBusy,

    [Description("the most it may look in 24 hours is used up")]
    DayFull,

    [Description("the credit for the model is used up")]
    NoCredit,

    [Description("the look came to nothing, and the program's log has why")]
    AiFailed
}
