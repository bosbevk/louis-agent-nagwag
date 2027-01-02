using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Photos.Streaming;

/// <summary>Why the Eye gives no photo every half second now, in the words the log has for it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum StreamTrouble
{
    /// <summary>The Eye has no such watch: it is an older one, or it is switched off there.</summary>
    [WireName("this Eye doesn't offer them")] NotOffered,

    /// <summary>Its camera is too warm to stay open.</summary>
    [WireName("its camera is too warm")] TooWarm,

    /// <summary>Nobody can tell how warm its camera is, which counts as too warm.</summary>
    [WireName("nobody can tell how warm its camera is")] WarmthUnread,

    /// <summary>Only one of its sensors notices movement, and what one alone may have in an hour is used up.</summary>
    [WireName("only one sensor notices movement, and its fast photos for this hour are used up")] OneSensorUsedUp,

    /// <summary>The Eye says no for another reason, such as sensors that noticed nothing.</summary>
    [WireName("the Eye doesn't allow them now")] NotAllowed,

    /// <summary>The Eye can't be reached, or what it answers can't be used.</summary>
    [WireName("the Eye can't be reached for them")] EyeLost,

    /// <summary>The Eye's program is older than this one, so what it says of its photos can't be read.</summary>
    [WireName("the Eye's program is older and must be updated")] OlderEye,

    /// <summary>Another Eye answers than the one the chat opened with.</summary>
    [WireName("another Eye answers")] AnotherEye
}
