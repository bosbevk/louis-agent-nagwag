using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Movements.Waking.Words;

/// <summary>
/// Why nobody can say what moved. It is decided by code and told in the program's own words, never the AI's.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum NoLook
{
    /// <summary>The hour's turns are used, so the next one waits until one is free again.</summary>
    [WireName("hour_full")] HourFull,

    /// <summary>The person was busy in the chat for as long as a turn may wait.</summary>
    [WireName("person_busy")] PersonBusy,

    /// <summary>The Eye doesn't say its camera is a pretend one, and a real one takes no photo unasked yet.</summary>
    [WireName("real_camera")] RealCamera,

    /// <summary>The Eye opened no event for the movement, and a photo by itself takes one.</summary>
    [WireName("no_event")] NoEvent,

    /// <summary>The Eye's newest event had its one photo already.</summary>
    [WireName("used_event")] UsedEvent,

    /// <summary>The Eye couldn't be reached, or its health couldn't be read.</summary>
    [WireName("eye_away")] EyeAway,

    /// <summary>Others had the camera for as long as the photo may take.</summary>
    [WireName("camera_busy")] CameraBusy,

    /// <summary>The Eye was asked for a photo and said no, which is also what a warm camera does.</summary>
    [WireName("refused")] Refused,

    /// <summary>The camera was asked, and no photo came.</summary>
    [WireName("no_photo")] NoPhoto,

    /// <summary>The photo came, and no reading of it did.</summary>
    [WireName("not_read")] NotRead,

    /// <summary>The AI failed, took too long or went over what one turn may use.</summary>
    [WireName("ai_failed")] AiFailed
}
