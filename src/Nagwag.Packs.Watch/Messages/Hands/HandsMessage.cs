using System.ComponentModel;
using LouisAgent.Abstractions.Messages;

namespace Nagwag.Packs.Watch.Messages.Hands;

/// <summary>What a model is told when it says what is in one person's hands.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum HandsMessage
{
    // How well it is answered was measured with just these words, so another word asks for another measurement.
    [Description("""
        A close-up of one person, from a camera at a home. Look only at the hands, and at what the person has on them.
        Answer with JSON: hands is "can not see" when a hand is dark, blurred, hidden or outside the picture,
        "holds something" when a hand has a thing in it, and "empty" only when you clearly see that both hands are open
        and empty; thing is what is in the hands, at most 6 words, or "not clear"; bag is what is on the back or
        shoulder, or "not seen".
        """)]
    Question,

    [Description("something that isn't clear")]
    Unclear
}
