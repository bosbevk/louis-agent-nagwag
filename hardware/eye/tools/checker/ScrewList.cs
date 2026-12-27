// Every screw of the housing, the ball and the bench stands, in both versions. The pipe's own come from pipe.scad's list;
// the rest are written here from the parts' sizes, apart from the drawing, so a mistake in a hole can't be copied into what it is checked against.
using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
namespace PipeCheck;

static class ScrewList
{
    static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    static Vector3 P(float x, float y, float z) => new(x, y, z);
    static readonly Placed[] None = { };

    /// <summary>The way up each holder prints, in its own export's frame. An upright hole closes up more than a sideways one, so its pilot is drawn bigger.</summary>
    static readonly Dictionary<string, Vector3> Up = new()
    {
        ["shell_front"] = Z, ["shell_back"] = Z, ["hood"] = Z, ["collar_back"] = Y, ["light_tray"] = Y, ["power_tray"] = Y, ["pi_bracket"] = Y, ["pir_holder"] = Y,
        ["pan_plate"] = Z, ["joint_carrier"] = Z, ["ball0"] = Z, ["ball1"] = Z, ["ball6"] = X, ["ball13"] = Z, ["ballcam_carrier"] = Z,
        ["bench_board_light"] = Z, ["bench_board_power"] = Z, ["bench_pi"] = Z, ["bench_radar"] = Y, ["bench_pir"] = Y, ["bench_yoke"] = Z
    };
    public static bool PrintsUpright(Screw s) { Matrix4x4.Invert(s.Holder.At, out var own); return MathF.Abs(Vector3.Dot(Vector3.TransformNormal(s.Along, own), Up[s.Holder.Piece])) > 0.7f; }

    public static List<Screw> All(ExportSet set) => Pipe(set).Concat(Boards(set.NoInsert)).Concat(Ball(set.NoInsert)).Concat(Stands()).ToList();

    /// <summary>What holds each of the pipe's screws and what it clamps. The wall's six go into plugs in the wall, so no piece holds them.</summary>
    static (string Holder, string Clamped) PipeParts(string name, Vector3 at) => name switch
    {
        "seam" => ("shell_front", "shell_back"), "cap" => (at.Y > 0 ? "shell_back" : "shell_front", "cap"), "collar clamp" => ("collar_back", "collar_front"),
        "pin flange" => ("hood", at.X > 0 ? "pin_r" : "pin_l"), "hub gear" => ("hood", "hub_gear"), "radar holder" => ("shell_front", "radar_holder"),
        "PIR holder" => ("shell_front", "pir_holder"), "PIR board" => ("pir_holder", "pir_m"), "speaker holder" => ("shell_front", "speaker_holder"),
        "light tray" => ("shell_back", "light_tray"), "power tray" => ("shell_back", "power_tray"), "Pi bracket" => ("shell_back", "pi_bracket"),
        "low cover" => ("shell_back", "vent_low_mesh"), "upper cover" => ("shell_back", "vent_up_mesh"),
        _ => throw new InvalidDataException($"pipe.scad lists a screw this checker doesn't know: {name}")
    };
    static IEnumerable<Screw> Pipe(ExportSet set)
    {
        foreach (var line in File.ReadLines(set.ScrewList).Where(l => l.Contains("F = [")))
        {
            var q = Regex.Matches(line[(line.IndexOf('[') + 1)..line.LastIndexOf(']')], "\"[^\"]*\"|\\[[^\\]]*\\]|[-0-9.e]+").Select(m => m.Value).ToArray();
            Vector3 V(string s) { var c = s.Trim('[', ']').Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray(); return P(c[0], c[1], c[2]); }
            string name = q[0].Trim('"'), kind = q[4].Trim('"'); if (name == "wall") continue;
            var (holder, clamped) = PipeParts(name, V(q[1])); var hold = kind.Contains("nut") ? Hold.Nut : kind.Contains("insert") ? Hold.Insert : Hold.OwnThread;
            yield return new(name, V(q[1]), Vector3.Normalize(V(q[2])), float.Parse(q[3], CultureInfo.InvariantCulture), kind.StartsWith("M2 ") ? 2f : 2.5f, hold, holder, new Placed[] { clamped }, None,
                q.Length > 6 ? float.Parse(q[6], CultureInfo.InvariantCulture) : 0);
        }
    }

    /// <summary>The boards' own screws in the pipe. The boards are drawn as plain blocks with no holes, so what a head sits on isn't checked.</summary>
    static IEnumerable<Screw> Boards(bool noInsert)
    {
        var hold = noInsert ? Hold.OwnThread : Hold.Insert;
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float z in new[] { 190f, 272f }) yield return new("light board", P(s * 33, 25.4f - 1.6f, z), Y, 6, 2.5f, hold, "light_tray", None, None);
            foreach (float z in new[] { 194f, 266f }) yield return new("power board", P(s * 26, -3.6f - 1.6f, z), Y, 6, 2.5f, hold, "power_tray", None, None);
            foreach (float z in new[] { 140.5f, 163.5f }) yield return new("Pi standoff", P(s * 29, 21 + 1.4f, z), -Y, 6, 2.5f, hold, "pi_bracket", None, None);
        }
        // the turning motor's two ears, 2.7 thick and 18.3 up its case, 8.6 one way from its shaft and 19.4 the other
        var turn = Matrix4x4.CreateRotationZ(135 * MathF.PI / 180) * Matrix4x4.CreateTranslation(33.9f * MathF.Cos(MathF.PI / 4), 33.9f * MathF.Sin(MathF.PI / 4), 79);
        foreach (float x in new[] { -8.6f, 19.4f }) yield return new("turning motor's ear", Vector3.Transform(P(x, 0, 21), turn), -Z, 6, 2, Hold.OwnThread, "pan_plate", None, None);
    }

    /// <summary>The ball's screws, in the ball's own frame: x right, y up, z forward.</summary>
    static IEnumerable<Screw> Ball(bool noInsert)
    {
        var hold = noInsert ? Hold.OwnThread : Hold.Insert; float longer = noInsert ? 8 : 6;
        var carrier = new Placed("ballcam_carrier", Matrix4x4.CreateTranslation(-31, 0, 14.4f)); var cover = new Placed("ballcam_cover", Matrix4x4.CreateTranslation(-31, 0, 12.3f));
        Placed[] inside = { "ball0", "ball1", "ball2", "ball3", "ball6", "ball7", "ball8", "ball9", "ball12", "ball13", "ball16", "ball17", "ball18", "joint_carrier", "joint_board_m" };
        foreach (var (x, y) in new[] { (0f, 48.5f), (33f, -33f), (-22f, -43.5f) }) yield return new("closing the ball", P(x, y, -20.5f), Z, 20, 2.5f, hold, "ball0", new Placed[] { "ball2", "ball1" }, inside);
        foreach (float x in new[] { -43.5f, -18.5f }) yield return new("camera carrier", P(x, 15.5f, 14.4f), Z, longer, 2.5f, hold, "ball0", new[] { carrier }, inside);
        foreach (float x in new[] { -40f, -22f }) yield return new("camera cover", P(x, -18.5f, 12.3f), Z, 6, 2.5f, hold, carrier, new[] { cover }, inside);
        foreach (var (x, y) in new[] { (-11.5f, 43.5f), (12.5f, 43.5f), (-6f, -33.5f), (12.5f, -33.5f) }) yield return new("thermal holder", P(x, y, 11.5f), Z, 6, 2.5f, hold, "ball0", new Placed[] { "ball13" }, inside);
        foreach (float x in new[] { 12.38f, -11.12f }) foreach (float y in new[] { 35.03f, -22.97f }) yield return new("thermal board", P(x, y, 19.1f), -Z, 6, 2.5f, Hold.OwnThread, "ball13", new Placed[] { "ball12" }, inside);
        yield return new("air sensor", P(-38.6f, -27.6f, 12.2f), Z, longer, 2.5f, hold, "ball0", new Placed[] { "ballair_holder" }, inside);
        yield return new("cable comb", P(38.5f, 26.5f, 0), -Z, longer, 2.5f, hold, "ball1", new Placed[] { "ball16" }, inside);
        foreach (float x in new[] { -2.5f, 18f }) yield return new("joint carrier", P(x, 12.6f, -12.4f), -Z, 6, 2.5f, Hold.OwnThread, "ball1", new Placed[] { "joint_carrier" }, inside);
        foreach (float x in new[] { -5.5f, 27.5f }) yield return new("joint board", P(x, 29, -8.3f), -Z, 6, 2, Hold.OwnThread, "joint_carrier", new Placed[] { "joint_board_m" }, inside);
        foreach (float y in new[] { 15.4f, -26.2f }) yield return new("nodding motor", P(noInsert ? -22.4f : -21.8f, y, 4.7f), X, longer, 2.5f, hold, "ball1", new Placed[] { "ball6" }, inside);
        foreach (float y in new[] { 8.6f, -19.4f }) yield return new("nodding motor's ear", P(-41.5f, y, 0), X, 6, 2, Hold.OwnThread, "ball6", new Placed[] { "ball7" }, None);
    }

    /// <summary>The bench stands' screws, each in its stand's frame with the part it holds set on it. The same in both versions.</summary>
    static IEnumerable<Screw> Stands()
    {
        foreach (var (stand, part, xs, ys) in new[] { ("bench_board_light", "light_tray", 44f, new[] { 22f, -28f }), ("bench_board_power", "power_tray", 44f, new[] { 37f, -37f }), ("bench_pi", "pi_bracket", 40f, new[] { 24f, -24f }) })
            foreach (int s in new[] { -1, 1 }) foreach (float y in ys) yield return new(stand, P(s * xs, y, 17.4f), -Z, 6, 2.5f, Hold.OwnThread, stand, new[] { StandList.On(stand, part) }, None);
        foreach (int s in new[] { -1, 1 })
        {
            yield return new("bench_radar", P(s * 42, 0, 28.1f), -Z, 8, 2.5f, Hold.OwnThread, "bench_radar", new[] { StandList.On("bench_radar", "radar_holder") }, None);
            yield return new("bench_pir", P(s * 20.2f, 0, 10.4f), -Z, 6, 2.5f, Hold.OwnThread, "bench_pir", new[] { StandList.On("bench_pir", "pir_holder") }, None);
            foreach (int k in new[] { -1, 1 }) yield return new("bench_yoke", P(s * 63.5f, k * 10.285f, 82.257f), -s * X, 6, 2.5f, Hold.OwnThread, "bench_yoke", new[] { StandList.On("bench_yoke", s > 0 ? "pin_r" : "pin_l") }, None);
        }
    }
}
