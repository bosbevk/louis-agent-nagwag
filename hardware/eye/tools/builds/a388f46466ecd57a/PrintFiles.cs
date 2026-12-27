// Each print file as it will be printed: one closed body, the same shape as the module that draws the piece alone, and room beside its neighbours.
// Draft 0.15's camera carrier passed every other job and was two carriers in one file, because those jobs read the carrier as the ball draws it.
using System.Numerics;
namespace PipeCheck;

/// <summary>One line of print-files.txt: a print file, or with Beside set a thing drawn beside it, and the name alone.sh gives its drawing.</summary>
sealed record PrintFile(string File, string Drawing, string? Beside);

static class PrintFiles
{
    const float Same = 0.005f;                              // a corner may be this far from the other's surface: OpenSCAD's text files keep six digits
    /// <summary>How far two solids that touch may read as one inside the other before it counts, as for the bench stands.</summary>
    public const float Touch = 0.02f;

    /// <summary>The list, each line with the file name alone.sh writes for it.</summary>
    public static List<PrintFile> Read(string list)
    {
        var all = new List<PrintFile>(); string file = "", name = ""; int k = 0;
        foreach (var q in System.IO.File.ReadLines(list).Where(l => l.Trim().Length > 0 && !l.StartsWith('#')).Select(l => l.Split('|').Select(x => x.Trim()).ToArray()))
        {
            if (q.Length != 4) throw new InvalidDataException($"print-files.txt: this line hasn't four columns: {string.Join(" | ", q)}");
            if (q[0].StartsWith('+')) { all.Add(new(file, $"{name}+{++k}", q[0][1..].Trim())); continue; }
            file = q[0]; name = file[..^4].Replace("/", "__"); k = 0; all.Add(new(file, name, null));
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
    static float Farthest(Mesh from, Mesh to) => from.A.Concat(from.B).Concat(from.C).Distinct().Max(p => MathF.Sqrt(to.Dist2(p)));
    static string Size(Mesh m) { var d = m.Max - m.Min; return $"{d.X:0.00} x {d.Y:0.00} x {d.Z:0.00}"; }

    /// <summary>One print file against its piece drawn alone, and against each thing drawn beside it.</summary>
    public static (string Line, List<string> Faults) Compare(string path, string drawings, PrintFile f, IEnumerable<PrintFile> beside, Func<Mesh, Mesh, float> gap)
    {
        var faults = new List<string>(); string alone = Path.Combine(drawings, f.Drawing + ".stl");
        if (!System.IO.File.Exists(path)) return ($"  {f.File}: missing", new() { "THE FILE IS MISSING" });
        var file = Mesh.Load(path); int bodies = file.Shells(), open = OpenEdges(file);
        if (bodies != 1) faults.Add($"{bodies} BODIES, and a print file must be one");
        if (open > 0) faults.Add($"NOT CLOSED: {open} edges without one triangle on each side");
        string line = $"  {f.File} {ExportSet.Short(path)}: {bodies} {(bodies == 1 ? "body" : "bodies")}, {(open == 0 ? "closed" : "open")}, {Size(file)}, {file.Volume():0.0} mm3";
        if (!System.IO.File.Exists(alone)) { faults.Add("NO DRAWING OF IT ALONE: run tools/alone.sh"); return (line, faults); }
        var drawn = Mesh.Load(alone); float far = MathF.Max(Farthest(file, drawn), Farthest(drawn, file)); double more = file.Volume() - drawn.Volume();
        if (far > Same || Math.Abs(more) > Math.Max(0.05, drawn.Volume() * 1e-5)) faults.Add($"NOT ITS PIECE: the piece drawn alone is {Size(drawn)}, {drawn.Volume():0.0} mm3; the file has {more:0.0} mm3 more, and a corner of one is {far:0.00} from the other");
        line += $"; drawn alone {Size(drawn)}, {drawn.Volume():0.0} mm3, farthest corner {far:0.0000}";
        foreach (var b in beside)
        {
            string other = Path.Combine(drawings, b.Drawing + ".stl"); if (!System.IO.File.Exists(other)) { faults.Add($"NO DRAWING OF {b.Beside}: run tools/alone.sh"); continue; }
            float g = gap(file, Mesh.Load(other)); line += $"; {b.Beside} {(g < 0 ? $"into {-g:0.00}" : g >= 5.99f ? "over 6" : $"{g:0.00}")}";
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
