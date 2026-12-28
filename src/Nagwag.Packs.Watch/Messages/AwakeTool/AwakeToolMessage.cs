using System.ComponentModel;

namespace Nagwag.Packs.Watch.Messages.AwakeTool;

/// <summary>What the AI that was woken reads from its own tools, beside what a photo's reading says.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum AwakeToolMessage
{
    [Description("No new picture was taken. You had your one look for this time, so go by what you were told of it.")]
    HadItsLook,

    [Description("There is no picture to go by. The program tells the person that, and why. What is there now isn't " +
                 "known, so end your turn with CannotTell.")]
    NothingSeen,

    [Description("Ended.")] Concluded,

    // The framework takes a tool's answer for a refusal by its first word, and then asks for the end again.
    [Description("Error: this isn't an end. SomethingNew and CannotTell need an answer, and SomethingNew and " +
                 "NothingNew are only for when you saw a picture in this turn.")]
    NotAnEnd
}
