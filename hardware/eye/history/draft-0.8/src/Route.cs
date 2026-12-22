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
        // draft 0.8: up the arm's channel (x 46.5 to 62, 16 wide), into the cup above its floor at 66, across to the 15 mm bore, up it to the plate, then to the sensors' board
        var inPipe = new Vector3[] { new(62, 0, 0), new(63, 0, 22), new(55, 0, 30), new(52, 0, 66), new(44, 0, 72), new(10, 0, 74), new(0, 0, 80), new(0, 0, 119), new(20, 10, 126), new(33, 21, 140) };
        float L(IEnumerable<Vector3> p) { var a = p.ToArray(); float s = 0; for (int i = 1; i < a.Length; i++) s += (a[i] - a[i - 1]).Length(); return s; }
        float ball = L(inBall.Select(B)), pin = 11.5f, pipe = L(inPipe);
        float loops = 2 * 40; // a slack loop of about 40 mm where each axis turns, nod and turn
        Console.WriteLine($"== The camera ribbon: in the ball {ball:0} mm, through the right pin {pin:0}, up the arm and the hub to the Pi's camera socket {pipe:0}, two slack loops {loops:0}: {ball + pin + pipe + loops:0} mm of the 500 mm ribbon ==");
        Console.WriteLine($"   wires from the joint board ({B(new Vector3(10,29,-9.9f))}) by the same way to the sensors' board: about {L(new[]{new Vector3(10,29,-9.9f), new(38.5f,18,3.6f), new(50.5f,0,0)}.Select(B)) + pin + pipe - 20 + loops:0} mm, against the 210 to 220 mm the order list allows from the joint to the body (cut at 320)");
        Console.WriteLine("   the 22-pin end of the ribbon must pass the 15 mm bore (draft 0.8, widened from 12) flat, beside the 21 wires on bare crimps, their housings crimped on after: its width is not on the maker's page (MEASURE); 22 contacts at 0.5 mm pitch suggest about 11.5 to 12, laid across the bore's middle it leaves two half circles 7.5 deep, and the 21 wires (about 1.1 mm each over insulation, a bundle about 5.5 round) fit in one, MEASURE on the test print S4");
    }
}
