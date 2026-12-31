using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;

/// <summary>Why a burst ended, in the words the log has for it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum PacketEnd
{
    /// <summary>Every checkpoint it was allowed is behind it.</summary>
    [WireName("it had all the packets it may take")] AllTaken,

    /// <summary>One last packet was taken, for a person out of view or sensors that went quiet.</summary>
    [WireName("nobody was in view any more, or the sensors were quiet")] LastCheck,

    /// <summary>The person asked for quiet.</summary>
    [WireName("quiet was asked for")] Quiet,

    /// <summary>The chat closes, or nothing more is heard of the sensors.</summary>
    [WireName("the chat or its listening ended")] ListeningOver,

    /// <summary>The visit it was for is over, and another one began.</summary>
    [WireName("another visit began")] AnotherVisit,

    /// <summary>The camera would have been another Eye's.</summary>
    [WireName("another Eye answers")] AnotherEye,

    /// <summary>The Eye refused a still, couldn't give one, or may not be asked.</summary>
    [WireName("the camera gave no still")] NoStill,

    /// <summary>It lasted as long as a turn may.</summary>
    [WireName("its time was up")] TimeUp,

    /// <summary>The model's provider had no credit for another read, or a spending limit was reached.</summary>
    [WireName("there was no credit for another read, or a spending limit was reached")] NoMoney,

    /// <summary>The model's provider doesn't take a packet's request.</summary>
    [WireName("the model takes no such request")] NotReadable,

    /// <summary>The detector gave no answer about the ordinary still, so no burst began.</summary>
    [WireName("the detector gave no answer, so it never began")] NoDetector,

    /// <summary>Something of our own went wrong.</summary>
    [WireName("a fault")] Fault
}
