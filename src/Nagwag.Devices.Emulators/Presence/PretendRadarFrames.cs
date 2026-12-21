using System.Buffers.Binary;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;

namespace Nagwag.Devices.Emulators.Presence;

/// <summary>
/// The radar's basic report frame as the real LD2410C sends it, built from a report, so the pretend radar speaks the
/// wire the driver reads, laid out as Hi-Link's serial protocol V1.07, section 2.3, says.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public static class PretendRadarFrames
{
    // The basic report's data, as the length field states it: the data type to the check byte.
    private const ushort DataLength = 13;
    private const byte BasicDataType = 0x02;
    private const byte InnerHead = 0xAA;
    private const byte InnerTail = 0x55;
    private const byte Check = 0x00;
    private const byte WrongCheck = 0x01;

    private static ReadOnlySpan<byte> Header => [0xF4, 0xF3, 0xF2, 0xF1];
    private static ReadOnlySpan<byte> Tail => [0xF8, 0xF7, 0xF6, 0xF5];

    /// <summary>The frame the radar sends for this report.</summary>
    public static byte[] Of(RadarReport report) =>
    [
        .. Header, .. Word(DataLength),
        BasicDataType, InnerHead, (byte)report.TargetState,
        .. Word(report.MovingCentimetres), checked((byte)report.MovingEnergy),
        .. Word(report.StillCentimetres), checked((byte)report.StillEnergy),
        .. Word(report.DetectionCentimetres), InnerTail, Check,
        .. Tail
    ];

    /// <summary>The frame for this report with its check byte wrong, which the driver refuses.</summary>
    public static byte[] Garbled(RadarReport report)
    {
        // The check byte sits just before the frame's tail.
        var frame = Of(report);
        frame[^(Tail.Length + 1)] = WrongCheck;
        return frame;
    }

    /// <summary>A number in two bytes, low byte first, as the radar sends a distance or a length.</summary>
    private static byte[] Word(int value)
    {
        var bytes = new byte[sizeof(ushort)];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, checked((ushort)value));
        return bytes;
    }
}
