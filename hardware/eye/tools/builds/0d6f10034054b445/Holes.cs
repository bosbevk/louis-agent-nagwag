// Each screw's hole, measured in the exported solids: that it was cut, its width, what holds the screw, the room past its tip, and the plastic round it.
using System.Numerics;
namespace PipeCheck;

/// <summary>A hole as it was measured, in millimetres along the screw from its head's seat. A hole with no end has End at infinity.</summary>
readonly record struct Hole(float From, float To, float Width, float End, float Wall, float Behind);

sealed class Holes(Func<string, Mesh> get)
{
    const float Step = 0.025f, Reach = 12f, Pitch = 0.06f;                        // how finely a hole is walked, how far past the tip, and how far a width may be off
    const float InsertHole = 3.2f, InsertLong = 4f, LeastInInsert = 2.5f;         // the insert's hole and length; one screw's width of thread in brass is taken as enough, and S7 has to show it
    const float NutHigh = 2f, NutAcross = 5f, LeastPastTip = 0.1f, ThinWall = 1f; // DIN 934's nut; under 0.1 past its tip a screw counts as bottoming; a wall under 1 is named
    const int Rays = 48;

    /// <summary>The pilot an M2 or an M2.5 is drawn, by the way it prints: Bambu Lab's screw-hole guide as housing.md reads it for ASA. MEASURE.</summary>
    static float Pilot(float size, bool upright) => size < 2.2f ? (upright ? 1.95f : 1.7f) : upright ? 2.45f : 2.2f;
    /// <summary>The least thread that guide asks for in plastic.</summary>
    static float LeastThread(float size) => size < 2.2f ? 4f : 3f;

    /// <summary>A piece as the screw's frame sees it: points and ways are carried back into the piece's own export.</summary>
    readonly struct View(Mesh mesh, Matrix4x4 at)
    {
        readonly Matrix4x4 back = Matrix4x4.Invert(at, out var i) ? i : throw new ArgumentException("a piece's place can't be undone");
        public bool Inside(Vector3 p) => mesh.Inside(Vector3.Transform(p, back));
        public List<float> Hits(Vector3 o, Vector3 d, float far)
        {
            var hits = mesh.Hits(Vector3.Transform(o, back), Vector3.TransformNormal(d, back), far);
            for (int i = hits.Count - 1; i > 0; i--) if (hits[i] - hits[i - 1] < 1e-4f) hits.RemoveAt(i);     // a ray through an edge two triangles share meets both
            return hits;
        }
    }
    View Of(Placed p) => new(get(p.Piece), p.At);

    /// <summary>The ways out from a screw's axis, all square to it.</summary>
    static Vector3[] Around(Vector3 along, int count)
    {
        var u = Vector3.Normalize(Vector3.Cross(along, MathF.Abs(along.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX)); var v = Vector3.Cross(along, u);
        return Enumerable.Range(0, count).Select(k => 2 * MathF.PI * k / count + 0.013f).Select(a => u * MathF.Cos(a) + v * MathF.Sin(a)).ToArray();
    }

    /// <summary>The round hole that holds the screw: the longest stretch of one width, no wider than an insert's, with plastic at least nine tenths of the way round.</summary>
    static Hole? Measure(View holder, Screw s)
    {
        var ways = Around(s.Along, Rays); var runs = new List<(float From, float To, float Width)>();
        for (float d = -0.5f + Step / 2; d < s.Length + Reach; d += Step)
        {
            var c = s.Seat + s.Along * d; if (holder.Inside(c)) continue;
            var r = ways.Select(w => holder.Hits(c, w, 4)).Select(h => h.Count == 0 ? 99f : h[0]).Order().ToArray();
            float mid = r[Rays / 2]; if (mid > 1.75f || mid < 0.5f) continue;
            var near = r.Where(x => MathF.Abs(x - mid) < 0.06f).ToArray(); if (near.Length < Rays * 0.9f) continue;
            float width = 2 * near.Max();
            if (runs.Count > 0 && d - runs[^1].To < Step && MathF.Abs(runs[^1].Width - width) < 0.05f) runs[^1] = (runs[^1].From, d + Step / 2, MathF.Max(runs[^1].Width, width));
            else runs.Add((d - Step / 2, d + Step / 2, width));
        }
        if (runs.Count == 0) return null;
        var run = runs.MaxBy(x => x.To - x.From); if (run.To - run.From < 0.5f) return null;
        var (end, behind) = EndOf(holder, s, run.From + 0.02f); float wall = 99;
        for (float d = run.From + 0.05f; d < run.To; d += 0.2f)
            foreach (var w in ways) { var h = holder.Hits(s.Seat + s.Along * d, w, 40); if (h.Count > 1) wall = MathF.Min(wall, h[1] - h[0]); }
        return new(run.From, run.To, run.Width, end, wall, behind);
    }

    /// <summary>Where the hole ends, on its axis and over the tip's face, and how much plastic stands behind that end.</summary>
    static (float End, float Behind) EndOf(View holder, Screw s, float from)
    {
        float end = float.PositiveInfinity, behind = float.PositiveInfinity;
        foreach (var off in Around(s.Along, 8).Select(w => w * (s.Size * 0.4f)).Append(Vector3.Zero))
        {
            var h = holder.Hits(s.Seat + s.Along * from + off, s.Along, 60); if (h.Count == 0) continue;
            end = MathF.Min(end, from + h[0]); if (h.Count > 1) behind = MathF.Min(behind, h[1] - h[0]);
        }
        return (end, behind);
    }

    /// <summary>One screw followed through: a line for the run, and each fault in it.</summary>
    public (string Line, List<string> Faults) Follow(Screw s)
    {
        var faults = new List<string>(); var holder = Of(s.Holder); bool upright = ScrewList.PrintsUpright(s);
        Seat(s, faults); Way(s, faults);
        string where = $"  {s.Name,-20} M{s.Size:0.#} x {s.Length:0} in {s.Holder.Piece} at ({s.Seat.X:0.0} {s.Seat.Y:0.0} {s.Seat.Z:0.0})";
        if (s.Hold == Hold.Nut) return ($"{where}: {Nut(holder, s, faults)}", faults);
        if (Measure(holder, s) is not { } hole)
        {
            bool solid = Enumerable.Range(1, (int)(s.Length / 0.25f) - 1).Any(k => holder.Inside(s.Seat + s.Along * (k * 0.25f)));
            faults.Add(solid ? "ITS HOLE ISN'T CUT: the screw runs into solid plastic" : "NOTHING ROUND IT: no plastic holds the screw"); return ($"{where}: no hole", faults);
        }
        bool insert = s.Hold == Hold.Insert; float drawn = insert ? InsertHole : Pilot(s.Size, upright);
        if (MathF.Abs(hole.Width - drawn) > Pitch) faults.Add($"WRONG SIZE: {hole.Width:0.00} wide, and {(insert ? "an insert" : $"an M{s.Size:0.#} printed {(upright ? "upright" : "sideways")}")} takes {drawn:0.00}");
        float to = insert ? MathF.Min(hole.To, hole.From + InsertLong) : hole.To, grip = MathF.Max(0, MathF.Min(to, s.Length) - hole.From), least = insert ? LeastInInsert : LeastThread(s.Size);
        if (insert && hole.To - hole.From < InsertLong - 0.05f) faults.Add($"TOO SHORT FOR ITS INSERT: {hole.To - hole.From:0.0} deep, and the insert is {InsertLong:0}");
        if (grip <= 0) faults.Add($"NEVER REACHES ITS {(insert ? "INSERT" : "THREAD")}: its tip ends {hole.From - s.Length:0.0} short of it");
        else if (grip < least - Pitch) faults.Add($"TOO LITTLE THREAD: {grip:0.0}, and it needs {least:0.0}");
        float past = hole.End - s.Length; if (past < LeastPastTip) faults.Add($"BOTTOMS: its hole ends {(past < 0 ? $"{-past:0.0} before its tip" : $"{past:0.00} past its tip")}");
        else if (past - s.Shut < LeastPastTip) faults.Add($"BOTTOMS WHEN SHUT: {past - s.Shut:0.0} past its tip");
        string room = float.IsPositiveInfinity(past) ? "goes right through" : $"{past:0.0} past the tip{(s.Shut > 0 ? $", {past - s.Shut:0.0} shut" : "")}, {(hole.Behind > 20 ? "over 20" : $"{hole.Behind:0.0}{(hole.Behind < ThinWall ? " (thin)" : "")}")} behind its end";
        return ($"{where}: {(insert ? "insert" : "own thread")}, printed {(upright ? "upright" : "sideways")}, {hole.Width:0.00} wide, {grip:0.0} {(insert ? "in the insert" : "of thread")}, {room}, thinnest wall {(hole.Wall > 20 ? "over 20" : $"{hole.Wall:0.0}")}{(hole.Wall < ThinWall ? " (thin)" : "")}", faults);
    }

    /// <summary>The head must sit on the first part it clamps, with nothing of that part in front of it.</summary>
    void Seat(Screw s, List<string> faults)
    {
        if (s.Clamped.Length == 0) return;
        var part = Of(s.Clamped[0]); var ring = Around(s.Along, 12).Select(w => s.Seat + w * (s.Size * 0.74f)).ToArray();
        if (ring.Count(p => part.Inside(p + s.Along * 0.1f)) < 9) faults.Add($"NO SEAT: its head doesn't rest on {s.Clamped[0].Piece}");
        if (ring.Any(p => part.Inside(p - s.Along * 0.1f))) faults.Add($"SUNK: its head is inside {s.Clamped[0].Piece}");
    }

    /// <summary>The shank must pass clear through what it clamps and everything else near it.</summary>
    void Way(Screw s, List<string> faults)
    {
        var ring = Around(s.Along, 8).Select(w => w * (s.Size * 0.48f)).Append(Vector3.Zero).ToArray();
        foreach (var part in s.Clamped.Concat(s.Through).Where(p => p.Piece != s.Holder.Piece).Distinct())
        {
            var view = Of(part);
            for (float d = 0.15f; d < s.Length; d += 0.1f)
                if (ring.Any(o => view.Inside(s.Seat + s.Along * d + o))) { faults.Add($"RUNS INTO {part.Piece} at {d:0.0} from its head"); break; }
        }
    }

    /// <summary>A nut in its slot: plastic in front of it to pull on, room for its height, flats that can't turn, and a screw that goes right through it.</summary>
    static string Nut(View holder, Screw s, List<string> faults)
    {
        var ring = Around(s.Along, 24).Select(w => w * 2.1f).ToArray(); float front = -1, from = -1, to = -1;
        for (float d = 0; d < s.Length + 4; d += Step)
        {
            int solid = ring.Count(o => holder.Inside(s.Seat + s.Along * d + o));
            if (front < 0 && solid >= 20) front = d;
            if (front >= 0 && from < 0 && solid == 0) from = d;
            if (from >= 0 && to < 0 && solid >= 20) to = d;
        }
        if (from < 0 || to < 0) { faults.Add("ITS NUT HAS NO SLOT"); return "no slot for its nut"; }
        var mid = s.Seat + s.Along * ((from + to) / 2);
        var across = Around(s.Along, 180).Select(w => (holder.Hits(mid, w, 30), holder.Hits(mid, -w, 30))).Where(h => h.Item1.Count > 0 && h.Item2.Count > 0).Min(h => h.Item1[0] + h.Item2[0]);
        if (to - from < NutHigh) faults.Add($"ITS NUT DOESN'T GO IN: the slot is {to - from:0.0} for a nut {NutHigh:0.0} high");
        if (across < NutAcross || across > NutAcross / MathF.Cos(MathF.PI / 6) - 0.2f) faults.Add($"ITS NUT {(across < NutAcross ? "DOESN'T GO IN" : "CAN TURN")}: the slot is {across:0.0} across");
        float through = s.Length + s.Shut - from - NutHigh;                          // the clamp's closing carries the screw on into the nut
        if (through < 0) faults.Add($"STOPS IN ITS NUT: its tip is {-through:0.0} short of the nut's far face when shut");
        var (end, behind) = EndOf(holder, s, from + 0.1f); float past = end - s.Length; if (past - s.Shut < LeastPastTip) faults.Add($"BOTTOMS: {past:0.0} past its tip, {past - s.Shut:0.0} when shut");
        return $"a nut, its slot {to - from:0.0} by {across:0.0}, {from - front:0.0} of plastic in front of it, {past:0.0} past the tip, {past - s.Shut:0.0} shut, its tip {MathF.Abs(through):0.0} {(through < 0 ? "short of" : "past")} the nut when shut, {behind:0.0} behind its end";
    }
}
