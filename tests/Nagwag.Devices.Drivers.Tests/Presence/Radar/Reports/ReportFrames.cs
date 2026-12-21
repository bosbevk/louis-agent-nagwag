namespace Nagwag.Devices.Drivers.Tests.Presence.Radar.Reports;

/// <summary>
/// The radar's report frames as bytes, built from Hi-Link's LD2410C serial protocol V1.07, section 2.3: a header,
/// a length of two bytes, the data with its own head, tail and check, and the frame's tail.
/// </summary>
internal static class ReportFrames
{
    /// <summary>The maker's own example of a basic report, from section 2.3.2: a still target, 81 cm moving.</summary>
    public static byte[] MakersBasicExample =>
    [
        0xF4, 0xF3, 0xF2, 0xF1, 0x0D, 0x00,
        0x02, 0xAA, 0x02, 0x51, 0x00, 0x00, 0x00, 0x00, 0x3B, 0x00, 0x00, 0x55, 0x00,
        0xF8, 0xF7, 0xF6, 0xF5
    ];

    /// <summary>
    /// The maker's own example of an engineering-mode report, from section 2.3.2, with each gate's energy.
    /// </summary>
    public static byte[] MakersEngineeringExample =>
    [
        0xF4, 0xF3, 0xF2, 0xF1, 0x23, 0x00,
        0x01, 0xAA, 0x03, 0x1E, 0x00, 0x3C, 0x00, 0x00, 0x39, 0x00, 0x00, 0x08, 0x08,
        0x3C, 0x22, 0x05, 0x03, 0x03, 0x04, 0x03, 0x06, 0x05,
        0x00, 0x00, 0x39, 0x10, 0x13, 0x06, 0x06, 0x08, 0x04,
        0x03, 0x05, 0x55, 0x00,
        0xF8, 0xF7, 0xF6, 0xF5
    ];

    /// <summary>
    /// A basic report as section 2.3.2's table lays it out: the state, the moving distance and energy, the still
    /// distance and energy, and the detection distance, each distance two bytes, low byte first.
    /// </summary>
    public static byte[] Basic(byte state = 0x01, ushort moving = 150, byte movingEnergy = 60, ushort still = 0,
        byte stillEnergy = 0, ushort detection = 150) =>
    [
        0xF4, 0xF3, 0xF2, 0xF1, 0x0D, 0x00,
        0x02, 0xAA, state, Low(moving), High(moving), movingEnergy, Low(still), High(still), stillEnergy,
        Low(detection), High(detection), 0x55, 0x00,
        0xF8, 0xF7, 0xF6, 0xF5
    ];

    /// <summary>A copy of a frame with one byte changed.</summary>
    public static byte[] With(byte[] frame, int index, byte value)
    {
        var changed = frame.ToArray();
        changed[index] = value;
        return changed;
    }

    /// <summary>Several frames, or bits of them, sent one after another.</summary>
    public static byte[] Joined(params byte[][] parts) => [.. parts.SelectMany(part => part)];

    /// <summary>The low byte of a distance, which the radar sends first.</summary>
    private static byte Low(ushort value) => (byte)(value & 0xFF);

    /// <summary>The high byte of a distance, which the radar sends second.</summary>
    private static byte High(ushort value) => (byte)(value >> 8);
}
