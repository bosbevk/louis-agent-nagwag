using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Speaking.Voices.Failures;

/// <summary>Why a voice made no sound, as a code for the log, never another program's own words.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum VoiceFailure
{
    /// <summary>The provider needs a key, and none is set. It is known before trying.</summary>
    [WireName("no_key")] NoKey,

    /// <summary>The voice or its program isn't on this computer. It is known before trying.</summary>
    [WireName("not_installed")] NotInstalled,

    /// <summary>The provider's service couldn't be reached.</summary>
    [WireName("not_reached")] NotReached,

    /// <summary>The provider's service said no, and its status says how.</summary>
    [WireName("refused")] Refused,

    /// <summary>The sound took longer to make than it was given.</summary>
    [WireName("timed_out")] TimedOut,

    /// <summary>The sound stopped coming before it was whole.</summary>
    [WireName("broken_off")] BrokenOff,

    /// <summary>
    /// What came is no sound the speaker can play, or the voice on this computer is known to make none.
    /// </summary>
    [WireName("bad_sound")] BadSound,

    /// <summary>The sound is longer than a sentence may last.</summary>
    [WireName("too_long")] TooLong,

    /// <summary>The voice's program couldn't start.</summary>
    [WireName("not_started")] NotStarted,

    /// <summary>The voice's program ended and said it had failed.</summary>
    [WireName("exit_failed")] ExitFailed,

    /// <summary>The voice's program was ended but hasn't gone yet, so no other is started beside it.</summary>
    [WireName("still_running")] StillRunning
}
