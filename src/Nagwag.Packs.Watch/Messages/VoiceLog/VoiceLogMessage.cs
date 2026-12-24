using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.VoiceLog.Holes;

namespace Nagwag.Packs.Watch.Messages.VoiceLog;

/// <summary>
/// What the log keeps of a sentence: which voice made it and how long it took, or why it made none, never the words.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum VoiceLogMessage
{
    [Description("The voice {Profile} made {Characters} characters into {SoundMs} ms of sound, in {MadeInMs} ms.")]
    [Holes(typeof(MadeHoles))]
    Made,

    [Description("The voice {Profile} made no sound: {Why}.")]
    [Holes(typeof(FailedHoles))]
    Failed,

    [Description("The voice {Profile} made no sound: {Why}, and its service answered {Status}.")]
    [Holes(typeof(FailedWithStatusHoles))]
    FailedWithStatus,

    [Description("Piper was told to end and hasn't gone. No other is started until it has.")]
    PiperStillRuns
}
