// The camera ribbon's and the wires' way from the ball to the boards, as straight runs between points of the drawing,
// against the lengths the electronics engineer's order list cuts (N3: read from that list, never a copy of it).
using System.Numerics;
using System.Text.RegularExpressions;
namespace PipeCheck;
static class Route
{
    public static void Run(string cut)
    {
        string orderList = Path.GetFullPath(Path.Combine(cut, "..", "electronics", "order-list.md"));
        // in the ball's own frame (x right, y up, z forward), then the pipe's frame at turn 0 and nod 0
        var inBall = new Vector3[] { new(-31, -12, 14), new(-10, 30, -6), new(38.5f, 18, 3.6f), new(50.5f, 0, 0) };
        Vector3 B(Vector3 v) => new(v.X, -v.Z, v.Y);
        // up the arm's channel (x 46.5 to 62, 16 wide), into the cup above its floor at 66, across to the 16 mm bore, up it, then to the sensors' board
        var inPipe = new Vector3[] { new(62, 0, 0), new(63, 0, 22), new(55, 0, 30), new(52, 0, 66), new(44, 0, 72), new(10, 0, 74), new(0, 0, 80), new(0, 0, 119), new(20, 10, 126), new(33, 21, 140) };
        float L(IEnumerable<Vector3> p) { var a = p.ToArray(); float s = 0; for (int i = 1; i < a.Length; i++) s += (a[i] - a[i - 1]).Length(); return s; }
        float ball = L(inBall.Select(B)), pin = 11.5f + 1.5f, pipe = L(inPipe);   // the pin 1.5 longer in draft 0.9 (N6)
        float loops = 2 * 40; // a slack loop of about 40 mm where each axis turns, nod and turn
        Console.WriteLine($"== The camera ribbon: in the ball {ball:0} mm, through the right pin {pin:0}, up the arm and the hub to the Pi's camera socket {pipe:0}, two slack loops {loops:0}: {ball + pin + pipe + loops:0} mm of the 500 mm ribbon ==");
        float joint = L(new[] { new Vector3(10, 29, -9.9f), new(38.5f, 18, 3.6f), new(50.5f, 0, 0) }.Select(B)) + pin + pipe - 20 + loops;
        Console.WriteLine($"   wires from the joint board to the sensors' board by the same way: about {joint:0} mm with the two slack loops; to the light and power boards about 100 more");
        if (!File.Exists(orderList)) { Console.WriteLine("   the order list is not at electronics/order-list.md: lengths NOT CHECKED"); return; }
        Console.WriteLine($"   the order list read: electronics/order-list.md, sha256 {Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(orderList))).ToLowerInvariant()[..16]}");
        foreach (var line in File.ReadLines(orderList).Where(l => l.StartsWith("|") && l.Contains("through the joint") && Regex.IsMatch(l, @"\|\s*[0-9.]+ m\s*\|")))
        {
            var cells = line.Split('|').Select(c => c.Trim()).ToArray(); string run = cells[1].Replace("**", ""); float cutMm = float.Parse(Regex.Match(line, @"\|\s*([0-9.]+) m\s*\|").Groups[1].Value) * 1000;
            // the plugs take 30 at each end; the heat sensor starts about 30 further into the ball; the light and power boards sit about 100 higher
            float need = joint + 60 + (run.Contains("Heat sensor") ? 30 : 0) + (run.Contains("light board") || run.Contains("power board") ? 100 : 0);
            Console.WriteLine($"   {run}: cut {cutMm:0}, needs about {need:0} with its plugs: {(cutMm >= need ? $"spare {cutMm - need:0}" : $"SHORT by {need - cutMm:0}")}");
        }
        Console.WriteLine("   the 22-pin end of the ribbon must pass the 15 mm bore flat, beside the 21 wires on bare crimps, their housings crimped on after: its width is not on the maker's page (MEASURE); 22 contacts at 0.5 mm pitch suggest about 11.5 to 12, laid across the bore's middle it leaves two half circles 7.5 deep, and the 21 wires (about 1.1 mm each over insulation, a bundle about 5.5 round) fit in one, MEASURE on the test print S6");
    }
}
