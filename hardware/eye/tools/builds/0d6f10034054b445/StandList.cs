// Each bench stand with the parts it holds, set on it as they are on the bench.
using System.Numerics;
namespace PipeCheck;

static class StandList
{
    /// <summary>A frame's move given by where a point's x, y and z land, each a row, and then a shift.</summary>
    static Matrix4x4 Move(Vector3 x, Vector3 y, Vector3 z, Vector3 shift) => new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, shift.X, shift.Y, shift.Z, 1);
    static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;

    /// <summary>From the pipe's frame to each stand's: a tray's or the bracket's back lies on posts 15 tall; the radar's and the PIR's window lies flat; the ball and the turning end stand 70 up.</summary>
    static readonly Dictionary<string, (Matrix4x4 At, string[] Holds)> Stands = new()
    {
        ["bench_board_light"] = (Move(X, -Z, Y, new(0, -231, 45.4f)), new[] { "light_tray", "light_m" }),
        ["bench_board_power"] = (Move(X, -Z, Y, new(0, -230, 16.4f)), new[] { "power_tray", "power_m" }),
        ["bench_pi"] = (Move(X, Z, -Y, new(0, 152, 3)), new[] { "pi_bracket", "pi_stack_m" }),
        ["bench_radar"] = (Move(-X, Z, Y, new(0, -146, 53.4f)), new[] { "radar_holder", "radar_m", "radar_shield" }),
        ["bench_pir"] = (Move(-X, Z, Y, new(0, -100, 53.4f)), new[] { "pir_holder", "pir_m" }),
        ["bench_yoke"] = (Matrix4x4.CreateTranslation(0, 0, 70), new[] { "pin_r", "pin_l" }),
        ["bench_turn"] = (Matrix4x4.CreateTranslation(0, 0, 70), new[] { "pan_plate", "servo_pan", "pinion", "hood", "hub_gear", "felt", "pin_r", "pin_l", "cap_r", "cap_l" })
    };
    public static Placed On(string stand, string part) => new(part, Stands[stand].At);
    public static IEnumerable<(string Stand, Placed[] Holds)> All => Stands.Select(s => (s.Key, s.Value.Holds.Select(p => new Placed(p, s.Value.At)).ToArray()));
}
