using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Speaking.Holes;

namespace Nagwag.Packs.Watch.Messages.Speaking;

/// <summary>
/// What the tool that says words aloud will answer, read by the model that called it. Today only why words may not be
/// said.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum SpeakingToolMessage
{
    [Description("Nothing was said: there were no words to say.")]
    Blank,

    [Description("""
        Nothing was said: this is {Letters} characters, and at most {MostLetters} are said at once. Shorten it only when
        the person asks.
        """)]
    [Holes(typeof(TooManyLettersHoles))]
    TooManyLetters,

    [Description("Nothing was said: the words hold < or >, and only plain words are said, never markup.")]
    Markup,

    [Description("Nothing was said: the words hold [[, which a voice can take for sound codes.")]
    SoundCodes,

    [Description("""
        Nothing was said: the words hold a character that can't be said, such as a new line or a tab, and only one plain
        line is said.
        """)]
    ControlCharacter
}
