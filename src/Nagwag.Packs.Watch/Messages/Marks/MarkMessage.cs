using System.ComponentModel;

namespace Nagwag.Packs.Watch.Messages.Marks;

/// <summary>Our own words for a mark on a photo, where the model's aren't taken.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum MarkMessage
{
    [Description("to see what they are doing")]
    PersonWhy,

    [Description("a thing")]
    AThing,

    [Description("it has writing")]
    HasWriting,

    [Description("it isn't clear what it is")]
    Unclear
}
