using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.VoiceSettings.Holes;

namespace Nagwag.Packs.Watch.Messages.VoiceSettings;

/// <summary>
/// Why a voice's setting was refused as a program started: the one line it is told in, and each reason that line can
/// give.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum VoiceSettingsMessage
{
    [Description("{Setting}: {Why}")]
    [Holes(typeof(RefusedHoles))]
    Refused,

    [Description("Write the short name of a voice listed under Voice:Profiles.")]
    ChoiceNotAVoice,

    [Description("The voice chosen here is listed for the other language.")]
    ChoiceOfAnotherLanguage,

    [Description("Write who makes this voice, one of: {Providers}.")]
    [Holes(typeof(ProviderUnknownHoles))]
    ProviderUnknown,

    [Description("Write the language this voice speaks, one of: {Languages}.")]
    [Holes(typeof(LanguageUnknownHoles))]
    LanguageUnknown,

    [Description("Write the provider's own name for the voice, with only letters, digits, - and _ in it.")]
    VoiceNotPlain,

    [Description("Going by its name, this voice doesn't speak the language it is listed for.")]
    VoiceOfAnotherLanguage,

    [Description("""
        An Azure voice needs a Piper voice of its own language to speak when it can't. Write that one's short name.
        """)]
    StandInMissing,

    [Description("No voice listed under Voice:Profiles has this short name.")]
    StandInUnknown,

    [Description("""
        The voice that stands in must be a Piper voice, since it has to work with no internet, and speak this voice's
        language.
        """)]
    StandInNotPiper,

    [Description("The voice that stands in is listed for the other language.")]
    StandInOfAnotherLanguage,

    [Description("Only an Azure voice has a stand-in. Take this setting out.")]
    StandInNotWanted,

    [Description("Write the speaker as a whole number from 0 up.")]
    SpeakerNotANumber,

    [Description("This voice has fewer speakers than that. They are counted from 0.")]
    SpeakerTooHigh,

    [Description("Only a Piper voice has speakers to choose from. Take this setting out.")]
    SpeakerNotWanted,

    [Description("""
        The Eye can't play sound at this voice's rate. Choose a Piper voice whose name ends in -medium or -high.
        """)]
    RateNotOurs,

    [Description("Write Azure's own name for the region, with only letters and digits, such as southafricanorth.")]
    RegionNotPlain,

    [Description("""
        This holds a space, a line break or a letter that can't be in a key. Copy the key from Azure again.
        """)]
    KeyNotPlain,

    [Description("Write the full path, from the drive or the root of this computer.")]
    PathNotFull
}
