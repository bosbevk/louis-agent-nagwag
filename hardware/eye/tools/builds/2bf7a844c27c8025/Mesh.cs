// A triangle mesh read from a binary STL, with a bounding-volume tree for nearest-point and ray queries.
using System.Numerics;
namespace PipeCheck;

public sealed class Mesh
{
    public readonly string Name;
    public readonly Vector3[] A, B, C;
    public Vector3 Min, Max;
    int[] order; Node[] nodes; int nodeCount;
    struct Node { public Vector3 Lo, Hi; public int Left, Right, Start, Count; }

    public Mesh(string name, Vector3[] a, Vector3[] b, Vector3[] c) { Name = name; A = a; B = b; C = c; Build(); }

    public static Mesh Load(string path, string name = null)
    {
        var bytes = File.ReadAllBytes(path);
        int n = BitConverter.ToInt32(bytes, 80);
        if (n < 0 || bytes.Length != 84 + 50L * n) return LoadAscii(path, name);
        var a = new Vector3[n]; var b = new Vector3[n]; var c = new Vector3[n];
        int o = 84;
        for (int i = 0; i < n; i++, o += 50)
        {
            a[i] = V(bytes, o + 12); b[i] = V(bytes, o + 24); c[i] = V(bytes, o + 36);
        }
        return new Mesh(name ?? Path.GetFileNameWithoutExtension(path), a, b, c);
    }
    static Mesh LoadAscii(string path, string name)
    {
        var vs = new List<Vector3>();
        foreach (var line in File.ReadLines(path))
        {
            var t = line.Trim(); if (!t.StartsWith("vertex")) continue;
            var p = t.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            vs.Add(new Vector3(float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture)));
        }
        int n = vs.Count / 3; var a = new Vector3[n]; var b = new Vector3[n]; var c = new Vector3[n];
        for (int i = 0; i < n; i++) { a[i] = vs[3 * i]; b[i] = vs[3 * i + 1]; c[i] = vs[3 * i + 2]; }
        return new Mesh(name ?? Path.GetFileNameWithoutExtension(path), a, b, c);
    }
    static Vector3 V(byte[] b, int o) => new(BitConverter.ToSingle(b, o), BitConverter.ToSingle(b, o + 4), BitConverter.ToSingle(b, o + 8));

    public Mesh Transformed(Matrix4x4 m, string name = null)
    {
        int n = A.Length; var a = new Vector3[n]; var b = new Vector3[n]; var c = new Vector3[n];
        for (int i = 0; i < n; i++) { a[i] = Vector3.Transform(A[i], m); b[i] = Vector3.Transform(B[i], m); c[i] = Vector3.Transform(C[i], m); }
        return new Mesh(name ?? Name, a, b, c);
    }
    public static Mesh Join(string name, IEnumerable<Mesh> parts)
    {
        var a = new List<Vector3>(); var b = new List<Vector3>(); var c = new List<Vector3>();
        foreach (var p in parts) { a.AddRange(p.A); b.AddRange(p.B); c.AddRange(p.C); }
        return new Mesh(name, a.ToArray(), b.ToArray(), c.ToArray());
    }

    void Build()
    {
        int n = A.Length; order = new int[n]; for (int i = 0; i < n; i++) order[i] = i;
        var cen = new Vector3[n]; Min = new Vector3(float.MaxValue); Max = new Vector3(float.MinValue);
        for (int i = 0; i < n; i++) { cen[i] = (A[i] + B[i] + C[i]) / 3; Min = Vector3.Min(Min, Vector3.Min(A[i], Vector3.Min(B[i], C[i]))); Max = Vector3.Max(Max, Vector3.Max(A[i], Vector3.Max(B[i], C[i]))); }
        nodes = new Node[Math.Max(1, 2 * n)]; nodeCount = 0;
        if (n > 0) Split(0, n, cen);
    }
    int Split(int start, int count, Vector3[] cen)
    {
        int id = nodeCount++;
        var lo = new Vector3(float.MaxValue); var hi = new Vector3(float.MinValue);
        for (int i = start; i < start + count; i++) { int t = order[i]; lo = Vector3.Min(lo, Vector3.Min(A[t], Vector3.Min(B[t], C[t]))); hi = Vector3.Max(hi, Vector3.Max(A[t], Vector3.Max(B[t], C[t]))); }
        nodes[id] = new Node { Lo = lo, Hi = hi, Left = -1, Right = -1, Start = start, Count = count };
        if (count <= 6) return id;
        var d = hi - lo; int axis = d.X > d.Y ? (d.X > d.Z ? 0 : 2) : (d.Y > d.Z ? 1 : 2);
        Array.Sort(order, start, count, Comparer<int>.Create((p, q) => Get(cen[p], axis).CompareTo(Get(cen[q], axis))));
        int half = count / 2;
        int l = Split(start, half, cen); int r = Split(start + half, count - half, cen);
        nodes[id].Left = l; nodes[id].Right = r; return id;
    }
    static float Get(Vector3 v, int a) => a == 0 ? v.X : a == 1 ? v.Y : v.Z;

    static float BoxDist2(Vector3 p, Vector3 lo, Vector3 hi) { var d = Vector3.Max(Vector3.Max(lo - p, p - hi), Vector3.Zero); return d.LengthSquared(); }

    /// <summary>The squared distance from p to the nearest point of the mesh, searching no further than limit.</summary>
    public float Dist2(Vector3 p, float limit2 = float.MaxValue) => Dist2(p, out _, limit2);
    /// <summary>Whether p looks to lie behind the nearest face, by that face's outward side: a quick first test before the rays.</summary>
    public bool Behind(Vector3 p, float limit2) { float d = Dist2(p, out var q, limit2); return q.tri >= 0 && Vector3.Dot(p - q.at, Vector3.Cross(B[q.tri] - A[q.tri], C[q.tri] - A[q.tri])) < 0; }
    public float Dist2(Vector3 p, out (int tri, Vector3 at) near, float limit2 = float.MaxValue)
    {
        near = (-1, default); if (nodeCount == 0) return float.MaxValue;
        float best = limit2; near = (-1, default); Span<int> stack = stackalloc int[128]; int sp = 0; stack[sp++] = 0;
        while (sp > 0)
        {
            var nd = nodes[stack[--sp]];
            if (BoxDist2(p, nd.Lo, nd.Hi) >= best) continue;
            if (nd.Left < 0)
            {
                for (int i = nd.Start; i < nd.Start + nd.Count; i++) { int t = order[i]; var c = Closest(p, A[t], B[t], C[t]); float d = (c - p).LengthSquared(); if (d < best) { best = d; near = (t, c); } }
                continue;
            }
            float dl = BoxDist2(p, nodes[nd.Left].Lo, nodes[nd.Left].Hi), dr = BoxDist2(p, nodes[nd.Right].Lo, nodes[nd.Right].Hi);
            if (dl < dr) { stack[sp++] = nd.Right; stack[sp++] = nd.Left; } else { stack[sp++] = nd.Left; stack[sp++] = nd.Right; }
        }
        return best;
    }

    /// <summary>Whether p is inside the closed mesh, by counting crossings along three rays and taking the majority.</summary>
    public bool Inside(Vector3 p)
    {
        if (p.X < Min.X || p.Y < Min.Y || p.Z < Min.Z || p.X > Max.X || p.Y > Max.Y || p.Z > Max.Z) return false;
        int votes = 0;
        foreach (var d in Dirs) if ((Crossings(p, d) & 1) == 1) votes++;
        return votes >= 2;
    }
    static readonly Vector3[] Dirs = { Vector3.Normalize(new(0.123f, 0.2311f, 0.965f)), Vector3.Normalize(new(0.951f, -0.187f, 0.246f)), Vector3.Normalize(new(-0.31f, 0.94f, -0.141f)) };
    int Crossings(Vector3 o, Vector3 d)
    {
        int k = 0; var inv = new Vector3(1 / d.X, 1 / d.Y, 1 / d.Z);
        Span<int> stack = stackalloc int[128]; int sp = 0; stack[sp++] = 0;
        while (sp > 0)
        {
            var nd = nodes[stack[--sp]];
            if (!HitsBox(o, inv, nd.Lo, nd.Hi, float.MaxValue)) continue;
            if (nd.Left < 0) { for (int i = nd.Start; i < nd.Start + nd.Count; i++) { int t = order[i]; if (RayTri(o, d, A[t], B[t], C[t]) > 0) k++; } continue; }
            stack[sp++] = nd.Left; stack[sp++] = nd.Right;
        }
        return k;
    }
    /// <summary>Every distance along the ray at which it crosses the mesh, up to far, in order.</summary>
    public List<float> Hits(Vector3 o, Vector3 d, float far)
    {
        var list = new List<float>(); var inv = new Vector3(1 / d.X, 1 / d.Y, 1 / d.Z);
        Span<int> stack = stackalloc int[128]; int sp = 0; stack[sp++] = 0;
        while (sp > 0)
        {
            var nd = nodes[stack[--sp]];
            if (!HitsBox(o, inv, nd.Lo, nd.Hi, far)) continue;
            if (nd.Left < 0) { for (int i = nd.Start; i < nd.Start + nd.Count; i++) { int t = order[i]; float h = RayTri(o, d, A[t], B[t], C[t]); if (h > 0 && h < far) list.Add(h); } continue; }
            stack[sp++] = nd.Left; stack[sp++] = nd.Right;
        }
        list.Sort(); return list;
    }
    static bool HitsBox(Vector3 o, Vector3 inv, Vector3 lo, Vector3 hi, float far)
    {
        var t1 = (lo - o) * inv; var t2 = (hi - o) * inv;
        var tmin = Vector3.Min(t1, t2); var tmax = Vector3.Max(t1, t2);
        float a = Math.Max(Math.Max(tmin.X, tmin.Y), Math.Max(tmin.Z, 0)); float b = Math.Min(Math.Min(tmax.X, tmax.Y), Math.Min(tmax.Z, far));
        return a <= b;
    }
    static float RayTri(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        var e1 = b - a; var e2 = c - a; var p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p);
        if (Math.Abs(det) < 1e-12f) return -1; float f = 1 / det; var s = o - a; float u = f * Vector3.Dot(s, p); if (u < 0 || u > 1) return -1;
        var q = Vector3.Cross(s, e1); float v = f * Vector3.Dot(d, q); if (v < 0 || u + v > 1) return -1; float t = f * Vector3.Dot(e2, q); return t > 1e-5f ? t : -1;
    }
    /// <summary>In double precision: in single, a triangle 40 long and a hair wide put the nearest point up to 0.03 off.</summary>
    static double Dot(Vector3 u, Vector3 v) => (double)u.X * v.X + (double)u.Y * v.Y + (double)u.Z * v.Z;
    public static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        var ab = b - a; var ac = c - a; var ap = p - a; double d1 = Dot(ab, ap), d2 = Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a;
        var bp = p - b; double d3 = Dot(ab, bp), d4 = Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b;
        double vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + (float)(d1 / (d1 - d3)) * ab;
        var cp = p - c; double d5 = Dot(ab, cp), d6 = Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c;
        double vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + (float)(d2 / (d2 - d6)) * ac;
        double va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return b + (float)((d4 - d3) / ((d4 - d3) + (d5 - d6))) * (c - b);
        double den = 1 / (va + vb + vc); return a + ab * (float)(vb * den) + ac * (float)(vc * den);
    }

    /// <summary>Points spread over the surface, about one per step-by-step square, with every corner included.</summary>
    public Vector3[] Samples(float step)
    {
        var pts = new List<Vector3>();
        for (int t = 0; t < A.Length; t++)
        {
            var a = A[t]; var b = B[t]; var c = C[t]; pts.Add(a);
            float l1 = (b - a).Length(), l2 = (c - a).Length(); int n1 = (int)Math.Ceiling(l1 / step), n2 = (int)Math.Ceiling(l2 / step); int n = Math.Max(n1, n2);
            if (n <= 1) { pts.Add((a + b + c) / 3); continue; }
            for (int i = 0; i <= n; i++) for (int j = 0; j <= n - i; j++) { if ((i == 0 && j == 0)) continue; pts.Add(a + (b - a) * (i / (float)n) + (c - a) * (j / (float)n)); }
        }
        return pts.ToArray();
    }

    public double Volume() { double v = 0; for (int i = 0; i < A.Length; i++) v += Vector3.Dot(A[i], Vector3.Cross(B[i], C[i])) / 6.0; return v; }
    public double Area() { double s = 0; for (int i = 0; i < A.Length; i++) s += Vector3.Cross(B[i] - A[i], C[i] - A[i]).Length() / 2.0; return s; }

    /// <summary>How many separate solids the mesh holds, joining triangles that share a corner.</summary>
    // each surface on its own: its box and its signed volume (negative is a hollow inside another)
    public List<(Vector3 lo, Vector3 hi, double vol)> ShellList()
    {
        var id = new Dictionary<(long, long, long), int>(); int n = A.Length; var parent = new List<int>();
        int Key(Vector3 v) { var k = ((long)Math.Round(v.X * 1000), (long)Math.Round(v.Y * 1000), (long)Math.Round(v.Z * 1000)); if (!id.TryGetValue(k, out int i)) { i = id.Count; id[k] = i; parent.Add(i); } return i; }
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        var ka = new int[n]; for (int t = 0; t < n; t++) { int a = Key(A[t]), b = Key(B[t]), c = Key(C[t]); ka[t] = a; parent[Find(a)] = Find(b); parent[Find(b)] = Find(c); }
        var g = new Dictionary<int, (Vector3 lo, Vector3 hi, double vol)>();
        for (int t = 0; t < n; t++) { int r = Find(ka[t]); (Vector3 lo, Vector3 hi, double vol) e = g.TryGetValue(r, out var x) ? x : (new Vector3(float.MaxValue), new Vector3(float.MinValue), 0.0); e.lo = Vector3.Min(e.lo, Vector3.Min(A[t], Vector3.Min(B[t], C[t]))); e.hi = Vector3.Max(e.hi, Vector3.Max(A[t], Vector3.Max(B[t], C[t]))); e.vol += Vector3.Dot(A[t], Vector3.Cross(B[t], C[t])) / 6.0; g[r] = e; }
        return g.Values.ToList();
    }
    public int Shells()
    {
        var id = new Dictionary<(long, long, long), int>(); int n = A.Length; var parent = new List<int>();
        int Key(Vector3 v) { var k = ((long)Math.Round(v.X * 1000), (long)Math.Round(v.Y * 1000), (long)Math.Round(v.Z * 1000)); if (!id.TryGetValue(k, out int i)) { i = id.Count; id[k] = i; parent.Add(i); } return i; }
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        for (int t = 0; t < n; t++) { int a = Key(A[t]), b = Key(B[t]), c = Key(C[t]); parent[Find(a)] = Find(b); parent[Find(b)] = Find(c); }
        var roots = new HashSet<int>(); for (int i = 0; i < parent.Count; i++) roots.Add(Find(i)); return roots.Count;
    }
}
