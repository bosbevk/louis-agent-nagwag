// Each print file as it will be printed: one closed body, the same shape as the module that draws the piece alone, and room beside its neighbours.
// Draft 0.15's camera carrier passed every other job and was two carriers in one file, because those jobs read the carrier as the ball draws it.
using System.Numerics;
namespace PipeCheck;

/// <summary>One line of print-files.txt: a print file, or with Beside set a thing drawn beside it; the name alone.sh gives its drawing; and what that drawing is made from.</summary>
sealed record PrintFile(string File, string Drawing, string Beside, string Source, string Settings, string Call);

static class PrintFiles
{
    const float Same = 0.005f;                              // a point may be this far from the other's surface: OpenSCAD's text files keep six digits
    const float Step = 0.6f;                                // the points stand this far apart on each face, as in the checks between neighbours
    /// <summary>How far two solids that touch may read as one inside the other before it counts, as for the bench stands.</summary>
    public const float Touch = 0.02f;

    /// <summary>The list, each line with the file name alone.sh writes for it.</summary>
    public static List<PrintFile> Read(string list)
    {
        var all = new List<PrintFile>(); string file = "", name = ""; int k = 0;
        foreach (var q in System.IO.File.ReadLines(list).Where(l => l.Trim().Length > 0 && !l.StartsWith('#')).Select(l => l.Split('|').Select(x => x.Trim()).ToArray()))
        {
            if (q.Length != 4) throw new InvalidDataException($"print-files.txt: this line hasn't four columns: {string.Join(" | ", q)}");
            if (q[0].StartsWith('+')) { all.Add(new(file, $"{name}+{++k}", q[0][1..].Trim(), q[1], q[2], q[3])); continue; }
            file = q[0]; name = file[..^4].Replace("/", "__"); k = 0; all.Add(new(file, name, null, q[1], q[2], q[3]));
        }
        return all;
    }

    /// <summary>The edges that don't have one triangle on each side: any at all, and the skin isn't one closed surface.</summary>
    static int OpenEdges(Mesh m)
    {
        var edges = new Dictionary<(Vector3, Vector3), int>();
        for (int t = 0; t < m.A.Length; t++) foreach (var (a, b) in new[] { (m.A[t], m.B[t]), (m.B[t], m.C[t]), (m.C[t], m.A[t]) }) if (a != b) edges[(a, b)] = edges.GetValueOrDefault((a, b)) + 1;
        return edges.Count(e => e.Value != 1 || edges.GetValueOrDefault((e.Key.Item2, e.Key.Item1)) != 1);
    }
    /// <summary>The farthest a point of one lies from the other's surface. Corners alone aren't enough: a straight hole's corners all lie on the two flat faces, wherever the hole is.</summary>
    static float Farthest(Mesh from, Mesh to) => from.A.Concat(from.B).Concat(from.C).Concat(from.Samples(Step)).Distinct().AsParallel().Max(p => MathF.Sqrt(to.Dist2(p)));
    /// <summary>The same triangles to the last bit, in any order: then the two are one shape, and no point needs measuring.</summary>
    static bool SameTriangles(Mesh m, Mesh o) => m.A.Length == o.A.Length && Triangles(m).SequenceEqual(Triangles(o));
    static IEnumerable<(Vector3, Vector3, Vector3)> Triangles(Mesh m) => Enumerable.Range(0, m.A.Length).Select(i => LowestFirst(m.A[i], m.B[i], m.C[i])).OrderBy(t => t, Comparer<(Vector3, Vector3, Vector3)>.Create(Order));
    static (Vector3, Vector3, Vector3) LowestFirst(Vector3 a, Vector3 b, Vector3 c) => Order(a, b) <= 0 && Order(a, c) <= 0 ? (a, b, c) : Order(b, a) <= 0 && Order(b, c) <= 0 ? (b, c, a) : (c, a, b);
    static int Order(Vector3 a, Vector3 b) => (a.X, a.Y, a.Z).CompareTo((b.X, b.Y, b.Z));
    static int Order((Vector3, Vector3, Vector3) a, (Vector3, Vector3, Vector3) b) { int x = Order(a.Item1, b.Item1); if (x == 0) x = Order(a.Item2, b.Item2); return x != 0 ? x : Order(a.Item3, b.Item3); }
    static string Size(Mesh m) { var d = m.Max - m.Min; return $"{d.X:0.00} x {d.Y:0.00} x {d.Z:0.00}"; }

    /// <summary>What alone.sh writes beside a drawing: the hash of the sources it came from, its settings and its call. Anything else, and the drawing is of another model.</summary>
    static bool DrawnFromToday(string drawing, string hash, PrintFile f)
    {
        static string Plain(string s) => string.Join(' ', s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        string stamp = Path.ChangeExtension(drawing, ".src"); return System.IO.File.Exists(stamp) && Plain(System.IO.File.ReadAllText(stamp)) == Plain($"{hash} {f.Settings} {f.Call}");
    }

    /// <summary>One print file against its piece drawn alone, and against each thing drawn beside it. A file that can't be read is its own fault, and the rest are still compared.</summary>
    public static (string Line, List<string> Faults) Compare(string path, string drawings, PrintFile f, IEnumerable<PrintFile> beside, Func<string, string> hashOf, Func<Mesh, Mesh, float> gap)
    {
        var faults = new List<string>(); string line = $"  {f.File}"; Mesh file;
        Mesh Drawing(PrintFile d, string what)
        {
            string at = Path.Combine(drawings, d.Drawing + ".stl"); if (!System.IO.File.Exists(at)) { faults.Add($"NO DRAWING OF {what}: run tools/alone.sh"); return null; }
            if (!DrawnFromToday(at, hashOf(d.Source), d)) faults.Add($"OLD DRAWING OF {what}: it wasn't made from today's {d.Source}, settings and call; run tools/alone.sh");
            try { return Mesh.Load(at); } catch (InvalidDataException e) { faults.Add($"THE DRAWING OF {what} CAN'T BE READ: {e.Message}"); return null; }
        }
        try { file = Mesh.Load(path); } catch (InvalidDataException e) { return (line + ": not read", new() { $"CAN'T BE READ: {e.Message}" }); }
        int bodies = file.Shells(), open = OpenEdges(file);
        if (bodies != 1) faults.Add($"{bodies} BODIES, and a print file must be one");
        if (open > 0) faults.Add($"NOT CLOSED: {open} edges without one triangle on each side");
        line += $" {ExportSet.Short(path)}: {bodies} {(bodies == 1 ? "body" : "bodies")}, {(open == 0 ? "closed" : "open")}, {Size(file)}, {file.Volume():0.0} mm3";
        var drawn = Drawing(f, "IT ALONE"); if (drawn == null) return (line, faults);
        bool same = SameTriangles(file, drawn); float far = same ? 0 : MathF.Max(Farthest(file, drawn), Farthest(drawn, file)); double more = file.Volume() - drawn.Volume();
        if (far > Same || !same && Math.Abs(more) > Math.Max(0.05, drawn.Volume() * 1e-5)) faults.Add($"NOT ITS PIECE: the piece drawn alone is {Size(drawn)}, {drawn.Volume():0.0} mm3; the file has {more:0.0} mm3 more, and a point of one is {far:0.00} from the other");
        line += same ? "; the same triangles as its piece drawn alone" : $"; drawn alone {Size(drawn)}, {drawn.Volume():0.0} mm3, farthest point {far:0.0000}";
        foreach (var b in beside)
        {
            var other = Drawing(b, b.Beside); if (other == null) continue;
            float g = gap(file, other); line += $"; {b.Beside} {(g < 0 ? $"into {-g:0.00}" : g >= 5.99f ? "over 6" : $"{g:0.00}")}";
            if (g < -Touch) faults.Add($"RUNS {-g:0.00} INTO {b.Beside}");
        }
        return (line, faults);
    }

    /// <summary>A box as a mesh, for a bought part whose sizes are written here from its maker's drawing.</summary>
    public static Mesh Box(string name, Vector3 lo, Vector3 hi)
    {
        var p = Enumerable.Range(0, 8).Select(i => new Vector3((i & 1) == 0 ? lo.X : hi.X, (i & 2) == 0 ? lo.Y : hi.Y, (i & 4) == 0 ? lo.Z : hi.Z)).ToArray();
        int[] t = { 0,2,1, 1,2,3, 4,5,6, 5,7,6, 0,1,4, 1,5,4, 2,6,3, 3,6,7, 0,4,2, 2,4,6, 1,3,5, 3,7,5 };
        return new(name, Pick(0), Pick(1), Pick(2)); Vector3[] Pick(int k) => Enumerable.Range(0, 12).Select(i => p[t[3 * i + k]]).ToArray();
    }
}
