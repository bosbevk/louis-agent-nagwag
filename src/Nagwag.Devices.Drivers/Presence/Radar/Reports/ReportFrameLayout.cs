using System.Buffers.Binary;

namespace Nagwag.Devices.Drivers.Presence.Radar.Reports;

/// <summary>
/// Where each byte of the radar's basic report frame sits and what it must hold, and the checks a frame must pass
/// before its report is believed.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal static class ReportFrameLayout
{
    /// <summary>The bytes every report frame opens with.</summary>
    public static ReadOnlySpan<byte> Header => [0xF4, 0xF3, 0xF2, 0xF1];

    /// <summary>The bytes every report frame closes with.</summary>
    public static ReadOnlySpan<byte> Tail => [0xF8, 0xF7, 0xF6, 0xF5];

    /// <summary>How many bytes of a frame must be in before its data type and length can be checked.</summary>
    public const int StartLength = DataTypeAt + 1;

    /// <summary>The whole basic frame: header, length, data and tail.</summary>
    public const int FrameLength = DataAt + DataLength + TailLength;

    private const int TailLength = 4;
    private const int LengthAt = 4;
    private const int DataAt = 6;
    private const int DataTypeAt = DataAt;
    private const int InnerHeadAt = DataAt + 1;
    private const int TargetStateAt = DataAt + 2;
    private const int MovingDistanceAt = DataAt + 3;
    private const int MovingEnergyAt = DataAt + 5;
    private const int StillDistanceAt = DataAt + 6;
    private const int StillEnergyAt = DataAt + 8;
    private const int DetectionDistanceAt = DataAt + 9;
    private const int InnerTailAt = DataAt + 11;
    private const int CheckAt = DataAt + 12;
    private const int TailAt = DataAt + DataLength;

    // The basic report's data, as the length field states it: the data type to the check byte.
    private const int DataLength = 13;
    private const byte BasicDataType = 0x02;
    private const byte InnerHead = 0xAA;
    private const byte InnerTail = 0x55;
    private const byte Check = 0x00;

    /// <summary>How many of the last bytes could be the start of a header whose rest hasn't come yet.</summary>
    public static int CountHeaderStartAtEnd(ReadOnlySpan<byte> bytes)
    {
        for (var kept = Math.Min(bytes.Length, Header.Length - 1); kept > 0; kept--)
        {
            if (bytes[^kept..].SequenceEqual(Header[..kept])) return kept;
        }

        return 0;
    }

    /// <summary>Finds what is wrong with a frame's data type and length, before waiting for the rest.</summary>
    public static FrameRefusal? FindStartRefusal(ReadOnlySpan<byte> start)
    {
        if (start[DataTypeAt] != BasicDataType) return FrameRefusal.WrongDataType;
        if (BinaryPrimitives.ReadUInt16LittleEndian(start[LengthAt..]) != DataLength) return FrameRefusal.WrongLength;
        return null;
    }

    /// <summary>Finds what is wrong with a whole frame whose start already passed.</summary>
    public static FrameRefusal? FindRefusal(ReadOnlySpan<byte> frame)
    {
        if (frame[InnerHeadAt] != InnerHead) return FrameRefusal.WrongInnerHead;
        if (frame[InnerTailAt] != InnerTail) return FrameRefusal.WrongInnerTail;
        if (frame[CheckAt] != Check) return FrameRefusal.WrongCheck;
        if (!frame.Slice(TailAt, TailLength).SequenceEqual(Tail)) return FrameRefusal.WrongTail;
        if (!Enum.IsDefined((RadarTargetState)frame[TargetStateAt])) return FrameRefusal.UnknownTargetState;
        return null;
    }

    /// <summary>The report a whole frame holds, once it passed every check.</summary>
    public static RadarReport ReportOf(ReadOnlySpan<byte> frame) =>
        new((RadarTargetState)frame[TargetStateAt],
            BinaryPrimitives.ReadUInt16LittleEndian(frame[MovingDistanceAt..]),
            frame[MovingEnergyAt],
            BinaryPrimitives.ReadUInt16LittleEndian(frame[StillDistanceAt..]),
            frame[StillEnergyAt],
            BinaryPrimitives.ReadUInt16LittleEndian(frame[DetectionDistanceAt..]));
}
