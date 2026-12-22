// The camera ribbon's and the wires' way from the ball to the boards, as straight runs between points of the drawing.
using System.Numerics;
namespace PipeCheck;
static class Route
{
    public static void Run()
    {
        // in the ball's own frame (x right, y up, z forward), then the pipe's frame at turn 0 and nod 0
        var inBall = new Vector3[] { new(-31, -12, 14), new(-10, 30, -6), new(38.5f, 18, 3.6f), new(50.5f, 0, 0) };
        Vector3 B(Vector3 v) => new(v.X, -v.Z, v.Y);
        var inPipe = new Vector3[] { new(62, 0, 0), new(63, 0, 22), new(57, 0, 30), new(55, 0, 61), new(12, 0, 66), new(0, 0, 70), new(0, 0, 119), new(20, 10, 126), new(33, 21, 140) };
        float L(IEnumerable<Vector3> p) { var a = p.ToArray(); float s = 0; for (int i = 1; i < a.Length; i++) s += (a[i] - a[i - 1]).Length(); return s; }
        float ball = L(inBall.Select(B)), pin = 11.5f, pipe = L(inPipe);
        float loops = 2 * 40; // a slack loop of about 40 mm where each axis turns, nod and turn
        Console.WriteLine($"== The camera ribbon: in the ball {ball:0} mm, through the right pin {pin:0}, up the arm and the hub to the Pi's camera socket {pipe:0}, two slack loops {loops:0}: {ball + pin + pipe + loops:0} mm of the 500 mm ribbon ==");
        Console.WriteLine($"   wires from the joint board ({B(new Vector3(10,29,-9.9f))}) by the same way to the sensors' board: about {L(new[]{new Vector3(10,29,-9.9f), new(38.5f,18,3.6f), new(50.5f,0,0)}.Select(B)) + pin + pipe - 20 + loops:0} mm, against the 210 to 220 mm the order list allows from the joint to the body (cut at 320)");
        Console.WriteLine("   the 22-pin end of the ribbon must pass the 12 mm bore: its width is not on the maker's page (MEASURE); 23 x 0.5 mm pitch suggests about 11.5 to 12");
    }
}
