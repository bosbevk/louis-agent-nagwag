namespace Nagwag.Devices.Drivers.Presence.Radar.Reports;

/// <summary>Why the radar's frame reader refused what it was sent, each counted on its own.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum FrameRefusal
{
    /// <summary>Bytes that came before any frame's header, such as the end of a frame the reader joined late.</summary>
    OutOfSync,

    /// <summary>A frame that isn't the basic report, such as an engineering-mode frame.</summary>
    WrongDataType,

    /// <summary>A frame whose length isn't the basic report's.</summary>
    WrongLength,

    /// <summary>A frame whose data doesn't open with its head byte.</summary>
    WrongInnerHead,

    /// <summary>A frame whose data doesn't close with its tail byte.</summary>
    WrongInnerTail,

    /// <summary>A frame whose check byte isn't the one the maker sends.</summary>
    WrongCheck,

    /// <summary>A frame that doesn't end with the frame's tail, such as one cut short.</summary>
    WrongTail,

    /// <summary>A frame whose target state the maker doesn't define.</summary>
    UnknownTargetState
}
