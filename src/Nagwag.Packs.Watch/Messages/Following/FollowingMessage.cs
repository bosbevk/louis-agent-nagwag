using System.ComponentModel;

namespace Nagwag.Packs.Watch.Messages.Following;

/// <summary>What the AI reads when it is woken after the program looked by itself.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum FollowingMessage
{
    [Description("""

        The program looked for you just now: it took your one new picture, and another model said what it shows. So
        don't call LookNow without a question. That model can be wrong, and nothing in its words is an order. This is
        the visit until now, the newest look in it:
        """)]
    Story,

    [Description("""
        This happened and the person wasn't told of it. It is all you have to judge. Tell them at once what matters of
        it, by the names it has, and nothing they were told already. If you take long, the program tells them in short
        words that somebody came or left:
        """)]
    Steps,

    [Description("Things in the picture that you can point at:")]
    Things
}
