using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Speech.Holes;

namespace Nagwag.Devices.Service.Messages.Speech;

/// <summary>What the speaker's tool answers a caller in words, read by the model that called it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum SpeechToolMessage
{
    [Description("""
        The text is {Characters} characters, more than the {MaxCharacters} the speaker says at once. Nothing was
        said.
        """)]
    [Holes(typeof(TooLongHoles))]
    TooLong,

    [Description("The text is blank, so there is nothing to say. Nothing was said.")]
    Blank,

    [Description("""
        The text holds < or >, and the speaker says only plain words, never markup. Nothing was said.
        """)]
    NotPlain,

    [Description("""
        The text holds a control character, such as a new line or a tab, and the speaker says only plain words on
        one line. Nothing was said.
        """)]
    ControlCharacter,

    [Description("The speaker is still speaking. Ask again once it has finished.")]
    Speaking,

    [Description("The camera's state changed after this call was let in, so the speaker wasn't asked. Ask again.")]
    StateChanged,

    [Description("""
        The speaker is resting after its last utterance. Seconds left before it speaks again: {SecondsLeft}.
        """)]
    [Holes(typeof(CoolingDownHoles))]
    CoolingDown,

    [Description("The speaker was cut off after {Seconds} seconds, so not all of it was said.")]
    [Holes(typeof(CutOffHoles))]
    CutOff,

    [Description("The speaker was cut off as the camera's state changed, so not all of it was said.")]
    CutOffByStateChange,

    [Description("The utterance was said in full.")]
    Spoken
}
