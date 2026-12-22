// The pipe's checks, run on the exported STLs. A check of a model: it proves nothing about a printed part.
using System.Numerics;
using System.Diagnostics;
using PipeCheck;
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture; System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;

Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Normal;
var po = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };
string dir = args[0], b6 = args[1]; var jobs = args.Skip(2).ToHashSet();
const float D2R = MathF.PI / 180;
var M = new Dictionary<string, Mesh>();
Mesh Get(string n) { if (!M.TryGetValue(n, out var m)) { var p = n.StartsWith("ball") ? Path.Combine(b6, n[4..] + ".stl") : Path.Combine(dir, n + ".stl"); m = Mesh.Load(p, n); M[n] = m; } return m; }

string[] FIXED_PRINTED = { "shell_front", "shell_back", "cap", "pan_plate", "radar_holder", "pir_holder", "speaker_holder", "light_tray", "power_tray", "pi_bracket", "mute_holder", "gland", "collar_front", "collar_back" };
string[] FIXED_BOUGHT = { "radar_m", "pir_m", "speaker_m", "mesh", "light_m", "power_m", "pi_stack_m", "mute_m", "jack_m", "mic_seals", "servo_pan", "pinion" };
string[] PAN = { "hood", "pin_r", "pin_l", "cap_r", "cap_l", "hub_gear", "felt" };
string[] BALL_OLD = { "ball0", "ball1", "ball2", "ball3", "ball4", "ball5", "ball6", "ball7", "ball8", "ball9", "ball12", "ball13", "ball16", "ball17", "ball18" };
string[] BALL_NEW = { "joint_carrier", "joint_board_m", "lens_sleeve", "ksd_screws", "plug_strip" };
string[] BALL = BALL_OLD.Concat(BALL_NEW).ToArray();
string[] FIXED = FIXED_PRINTED.Concat(FIXED_BOUGHT).ToArray();
string[] PRINTED = FIXED_PRINTED.Concat(new[] { "hood", "pin_r", "pin_l", "cap_r", "cap_l", "hub_gear", "pinion", "cap_plug", "joint_carrier", "lens_sleeve", "plug_strip" }).ToArray();

Matrix4x4 PanM(float p) => Matrix4x4.CreateRotationZ(-p * D2R);
Matrix4x4 BallM(float p, float t) => Matrix4x4.CreateRotationX(90 * D2R) * Matrix4x4.CreateRotationX(-t * D2R) * Matrix4x4.CreateRotationZ(-p * D2R);
var samples = new Dictionary<string, Vector3[]>();
Vector3[] S(string n) { lock (samples) { if (!samples.TryGetValue(n, out var s)) { s = Get(n).Samples(0.6f); samples[n] = s; } return s; } }

// the least gap between two parts placed by their matrices; a negative answer is how deep one goes into the other
float Gap(string a, Matrix4x4 ma, string b, Matrix4x4 mb, float lim = 6f)
{
    Mesh A = Get(a), B = Get(b); float best = lim;
    Matrix4x4.Invert(ma, out var ia); Matrix4x4.Invert(mb, out var ib);
    var ab = mb * ia; var ba = ma * ib;   // b's points into a's frame, a's points into b's frame
    // quick reject on the two boxes, by the corners of b's box in a's frame
    foreach (var (pts, m, other) in new[] { (S(b), ab, A), (S(a), ba, B) })
    {
        foreach (var p0 in pts)
        {
            var p = Vector3.Transform(p0, m);
            if (p.X < other.Min.X - lim || p.Y < other.Min.Y - lim || p.Z < other.Min.Z - lim || p.X > other.Max.X + lim || p.Y > other.Max.Y + lim || p.Z > other.Max.Z + lim) continue;
            float d = MathF.Sqrt(other.Dist2(p, lim * lim));
            if (d < lim && (d < 0.3f || other.Behind(p, lim * lim)) && other.Inside(p)) { if (-d < best) best = -d; }
            else if (d < best && best > 0) best = d;
        }
    }
    return best;
}
bool BoxesNear(string a, Matrix4x4 ma, string b, Matrix4x4 mb, float lim)
{
    (Vector3 lo, Vector3 hi) Box(Mesh m, Matrix4x4 t) { var lo = new Vector3(float.MaxValue); var hi = new Vector3(float.MinValue); for (int i = 0; i < 8; i++) { var c = new Vector3((i & 1) == 0 ? m.Min.X : m.Max.X, (i & 2) == 0 ? m.Min.Y : m.Max.Y, (i & 4) == 0 ? m.Min.Z : m.Max.Z); var q = Vector3.Transform(c, t); lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); } return (lo, hi); }
    var (l1, h1) = Box(Get(a), ma); var (l2, h2) = Box(Get(b), mb);
    return l1.X <= h2.X + lim && l2.X <= h1.X + lim && l1.Y <= h2.Y + lim && l2.Y <= h1.Y + lim && l1.Z <= h2.Z + lim && l2.Z <= h1.Z + lim;
}
string F(float g) => g >= 5.99f ? ">6" : g < 0 ? $"INTO {-g:0.00}" : $"{g:0.00}";
var I = Matrix4x4.Identity;

if (jobs.Contains("solids"))
{
    Console.WriteLine("== Each printed piece: separate solids, size, bed, volume, print time estimate (no slicer: volume model) ==");
    Console.WriteLine("piece | solids | size x y z mm | fits 220 | volume cm3 | plastic cm3 | grams ASA | hours (estimate)");
    double tot = 0, totg = 0;
    foreach (var n in PRINTED)
    {
        var m = Get(n); var d = m.Max - m.Min; var s = new[] { d.X, d.Y, d.Z }.OrderBy(x => x).ToArray();
        double v = m.Volume() / 1000, a = m.Area(); double shell = Math.Min(v * 1000, a * 0.9); double plastic = (shell + 0.2 * (v * 1000 - shell)) / 1000;
        double hours = (plastic * 1000 / 5.0 + 300) / 3600 * 1.25; tot += hours; totg += plastic * 1.07;
        Console.WriteLine($"{n} | {m.Shells()} | {d.X:0} x {d.Y:0} x {d.Z:0} | {(s[2] <= 220 ? "yes" : "NO")} | {v:0.0} | {plastic:0.0} | {plastic * 1.07:0} | {hours:0.0}");
    }
    Console.WriteLine($"total about {tot:0} hours of printing, about {totg:0} g of ASA, before supports");
}

if (jobs.Contains("static"))
{
    Console.WriteLine("== Fixed parts against each other (pairs whose boxes come within 1 mm) ==");
    var pairs = new List<(string, string)>();
    for (int i = 0; i < FIXED.Length; i++) for (int j = i + 1; j < FIXED.Length; j++) if (BoxesNear(FIXED[i], I, FIXED[j], I, 1)) pairs.Add((FIXED[i], FIXED[j]));
    var res = new (string, string, float)[pairs.Count];
    Parallel.For(0, pairs.Count, po, k => res[k] = (pairs[k].Item1, pairs[k].Item2, Gap(pairs[k].Item1, I, pairs[k].Item2, I, 3)));
    foreach (var r in res.OrderBy(r => r.Item3)) if (r.Item3 < 1.0f) Console.WriteLine($"{r.Item1} ~ {r.Item2}: {F(r.Item3)}");
    Console.WriteLine("== The turning parts against each other, and the pins against the ball, at rest ==");
    { var tp = new List<(string, string)>(); for (int i = 0; i < PAN.Length; i++) for (int j = i + 1; j < PAN.Length; j++) tp.Add((PAN[i], PAN[j])); var tr = new (string, string, float)[tp.Count]; Parallel.For(0, tp.Count, po, k => tr[k] = (tp[k].Item1, tp[k].Item2, BoxesNear(tp[k].Item1, I, tp[k].Item2, I, 1) ? Gap(tp[k].Item1, I, tp[k].Item2, I, 3) : 6)); foreach (var r in tr.OrderBy(r => r.Item3)) if (r.Item3 < 1.0f) Console.WriteLine($"{r.Item1} ~ {r.Item2}: {F(r.Item3)}"); }
    Console.WriteLine("== Inside the ball: the new pieces against draft 0.6's ==");
    var bp = new List<(string, string)>();
    foreach (var a in new[]{"ball0","ball2","ball3"}) foreach (var b in BALL_OLD) if (a != b && !bp.Contains((b, a))) bp.Add((a, b));
    foreach (var a in BALL_NEW) foreach (var b in BALL) if (a != b && string.CompareOrdinal(a, b) < 0 || (BALL_OLD.Contains(b))) if (a != b && BoxesNear(a, I, b, I, 1)) bp.Add((a, b));
    var br = new (string, string, float)[bp.Count];
    Parallel.For(0, bp.Count, po, k => br[k] = (bp[k].Item1, bp[k].Item2, Gap(bp[k].Item1, I, bp[k].Item2, I, 3)));
    foreach (var r in br.OrderBy(r => r.Item3)) if (r.Item3 < 1.0f) Console.WriteLine($"{r.Item1} ~ {r.Item2}: {F(r.Item3)}");
}

if (jobs.Contains("sweep"))
{
    Console.WriteLine("== The ball can't reach a fixed part at any pose: the farthest ball point from its middle against the nearest fixed point ==");
    float rb = BALL.Max(n => S(n).Max(p => p.Length()));
    foreach (var n in FIXED) { float rf = MathF.Sqrt(Get(n).Dist2(Vector3.Zero)); if (rf < rb + 3) Console.WriteLine($"  near: {n} {rf:0.0} from the middle"); }
    float rfix = FIXED.Min(n => MathF.Sqrt(Get(n).Dist2(Vector3.Zero)));
    Console.WriteLine($"  ball reaches {rb:0.0}; nearest fixed part {rfix:0.0} => {(rb < rfix ? "clear at every turn and nod, by " + (rfix - rb).ToString("0.0") : "SWEEP NEEDED")}");

    Console.WriteLine("== The ball nodding against the turning end, -40 to 40 degrees in half degrees (both turn together, so the turn doesn't matter) ==");
    var pairs = new List<(string, string)>(); foreach (var a in BALL) foreach (var b in PAN) pairs.Add((a, b));
    var tilts = Enumerable.Range(0, 161).Select(i => -40f + i * 0.5f).ToArray();
    var gaps = new System.Collections.Concurrent.ConcurrentDictionary<(string, string, float), float>();
    var work = (from pr in pairs from t in tilts select (pr, t)).ToArray(); foreach (var n in BALL.Concat(PAN)) S(n);
    Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(work, true), po, w => { var mb = BallM(0, w.t); gaps[(w.pr.Item1, w.pr.Item2, w.t)] = BoxesNear(w.pr.Item1, mb, w.pr.Item2, I, 6) ? Gap(w.pr.Item1, mb, w.pr.Item2, I) : 6; });
    foreach (var pr in pairs.Select(pr => (pr, g: tilts.Select(t => (t, g: gaps[(pr.Item1, pr.Item2, t)])).OrderBy(x => x.g).First())).OrderBy(x => x.g.g)) if (pr.g.g < 3) Console.WriteLine($"  {pr.pr.Item1} ~ {pr.pr.Item2}: least {F(pr.g.g)} at nod {pr.g.t:0.0}");
    foreach (var lim in new[] { 35f, 40f }) { var w = gaps.Where(k => MathF.Abs(k.Key.Item3) <= lim && !(k.Key.Item1 == "ball7" && k.Key.Item2 == "pin_l")).OrderBy(k => k.Value).First(); Console.WriteLine($"  within +-{lim}: least {F(w.Value)} ({w.Key.Item1} ~ {w.Key.Item2} at nod {w.Key.Item3}), the nodding motor and its horn on the left pin left out, the horn being screwed to the pin"); }

    Console.WriteLine("== The turning end against the fixed parts, -45 to 45 degrees in half degrees ==");
    var pp = new List<(string, string)>(); foreach (var a in PAN) foreach (var b in FIXED) if (!(a == "hub_gear" && b == "pinion")) pp.Add((a, b));
    var pans = Enumerable.Range(0, 181).Select(i => -45f + i * 0.5f).ToArray();
    var pw = new Dictionary<(string, string), (float g, float p, float g35)>(); var lk = new object();
    var pg = new System.Collections.Concurrent.ConcurrentDictionary<(string, string, float), float>(); foreach (var n in FIXED) S(n);
    Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create((from pr in pp from p in pans select (pr, p)).ToArray(), true), po, w => { var m = PanM(w.p); pg[(w.pr.Item1, w.pr.Item2, w.p)] = BoxesNear(w.pr.Item1, m, w.pr.Item2, I, 6) ? Gap(w.pr.Item1, m, w.pr.Item2, I) : 6; });
    foreach (var pr in pp) { var all = pans.Select(p => (p, g: pg[(pr.Item1, pr.Item2, p)])).ToArray(); var mn = all.OrderBy(x => x.g).First(); pw[pr] = (mn.g, mn.p, all.Where(x => MathF.Abs(x.p) <= 35).Min(x => x.g)); }
    foreach (var kv in pw.OrderBy(k => k.Value.g)) if (kv.Value.g < 3) Console.WriteLine($"  {kv.Key.Item1} ~ {kv.Key.Item2}: least {F(kv.Value.g)} at turn {kv.Value.p:0.0}; within +-35: {F(kv.Value.g35)}");
    // the stop: first touch of the hub gear's tab on the plate's posts each way
    foreach (var sgn in new[] { 1, -1 }) { float hit = float.NaN; for (float p = 0; p <= 60; p += 0.25f) { if (Gap("hub_gear", PanM(sgn * p), "pan_plate", I, 1) <= 0.0f) { hit = p; break; } } Console.WriteLine($"  the stop meets its post at turn {(sgn > 0 ? "+" : "-")}{hit:0.00}"); }
}

if (jobs.Contains("slide"))
{
    Console.WriteLine("== Each part slid out along its way in, against what is already there (least gap along the way after the first 0.5 mm) ==");
    var back = new[] { "shell_back", "mic_seals" };
    var steps = new (string what, string[] parts, Vector3 dir, float len, string[] against)[] {
        ("mute switch and holder, out of the back shell", new[]{"mute_holder","mute_m"}, -Vector3.UnitY, 20, back),
        ("24 V socket, up out of its collar (it goes in from the top, before the cap)", new[]{"jack_m"}, Vector3.UnitZ, 70, back.Concat(new[]{"mute_holder","mute_m"}).ToArray()),
        ("light tray with its board", new[]{"light_tray","light_m"}, -Vector3.UnitY, 80, back.Concat(new[]{"mute_holder","mute_m","jack_m"}).ToArray()),
        ("power tray with its board", new[]{"power_tray","power_m"}, -Vector3.UnitY, 80, back.Concat(new[]{"mute_holder","mute_m","jack_m","light_tray","light_m"}).ToArray()),
        ("Pi bracket with its stack", new[]{"pi_bracket","pi_stack_m"}, -Vector3.UnitY, 80, back.Concat(new[]{"mute_holder","mute_m","jack_m","light_tray","light_m","power_tray","power_m"}).ToArray()),
        ("plate, motor, gears and turning end as one", new[]{"pan_plate","servo_pan","pinion","hub_gear","hood","felt"}, -Vector3.UnitY, 90, back.Concat(new[]{"mute_holder","mute_m","jack_m","light_tray","light_m","power_tray","power_m","pi_bracket","pi_stack_m"}).ToArray()),
        ("radar and holder, into the front shell", new[]{"radar_holder","radar_m"}, Vector3.UnitY, 30, new[]{"shell_front"}),
        ("PIR and holder", new[]{"pir_holder","pir_m"}, Vector3.UnitY, 30, new[]{"shell_front","radar_holder","radar_m"}),
        ("speaker, holder and mesh", new[]{"speaker_holder","speaker_m","mesh"}, Vector3.UnitY, 40, new[]{"shell_front","radar_holder","radar_m","pir_holder","pir_m"}),
        ("front shell with all its parts, off the back", new[]{"shell_front","radar_holder","radar_m","pir_holder","pir_m","speaker_holder","speaker_m","mesh"}, -Vector3.UnitY, 90, back.Concat(new[]{"mute_holder","mute_m","jack_m","light_tray","light_m","power_tray","power_m","pi_bracket","pi_stack_m","pan_plate","servo_pan","pinion","hub_gear","hood","felt"}).ToArray()),
        ("cap, up", new[]{"cap"}, Vector3.UnitZ, 40, FIXED.Except(new[]{"cap","collar_front","collar_back"}).ToArray()),
        ("front collar", new[]{"collar_front"}, -Vector3.UnitY, 30, new[]{"shell_front","shell_back","cap","collar_back"}),
        ("back collar with its wall arm", new[]{"collar_back"}, Vector3.UnitY, 30, new[]{"shell_front","shell_back","cap"}),
        ("right side cap", new[]{"cap_r"}, Vector3.UnitX, 20, new[]{"hood","pin_r"}),
        ("left side cap", new[]{"cap_l"}, -Vector3.UnitX, 20, new[]{"hood","pin_l"}),
        ("right pin, out of the ball and arm", new[]{"pin_r"}, Vector3.UnitX, 25, new[]{"hood"}.Concat(BALL).ToArray()),
        ("left pin", new[]{"pin_l"}, -Vector3.UnitX, 25, new[]{"hood"}.Concat(BALL.Except(new[]{"ball7"})).ToArray()),
        ("the ball, down out of the turning end, pins out", BALL, -Vector3.UnitZ, 90, new[]{"hood","hub_gear","felt"}),
        ("the ball, turned a quarter in the yoke with its pins out, then down", BALL, -Vector3.UnitZ, 90, new[]{"hood","hub_gear","felt"}),
    };
    int from = int.TryParse(Environment.GetEnvironmentVariable("SLIDE_FROM"), out var f0) ? f0 : 0;
    foreach (var st in steps.Skip(from))
    {
        float least = 6; string who = ""; float at = 0;
        var pairs = (from a in st.parts from b in st.against where a != b select (a, b)).ToList();
        var lk = new object();
        var steps2 = Enumerable.Range(1, (int)(st.len / 0.5f)).Select(i => i * 0.5f).ToArray();
        Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create((from pr in pairs from s in steps2 select (pr, s)).ToArray(), true), po, w =>
        {
            var pr = w.pr; float s = w.s;
            bool ball = pr.a.StartsWith("ball") || BALL_NEW.Contains(pr.a); bool ballB = pr.b.StartsWith("ball") || BALL_NEW.Contains(pr.b);
            var baseA = ball ? BallM(st.what.Contains("quarter") ? 90 : 0, 0) : I; var baseB = ballB ? BallM(0, 0) : I;
            var m = baseA * Matrix4x4.CreateTranslation(st.dir * s);
            if (!BoxesNear(pr.a, m, pr.b, baseB, 2)) return;
            float g = Gap(pr.a, m, pr.b, baseB, 2);
            lock (lk) if (g < least) { least = g; who = $"{pr.a} ~ {pr.b}"; at = s; }
        });
        Console.WriteLine($"  {st.what}: {(least < -0.1f ? "BLOCKED" : "free")}, least {F(least)} ({who} at {at:0.0} mm)");
    }
}

if (jobs.Contains("rays"))
{
    var all = FIXED.Concat(PAN).ToArray();
    // the radar: from its face, 60 degrees each way across and 35 up and down; the only thing allowed in the way is the flat window
    {
        Console.WriteLine("== The radar's view: rays from the aerials' face, 60 degrees each way, 35 up and down ==");
        const float YRA = -37.1f, YFI = -49.5f, YF = -53.4f; int total = 0, clear = 0; float minPath = 99, maxPath = 0; var block = new Dictionary<string, int>();
        for (float x = -6f; x <= 6f; x += 3f) for (float z = 126f; z <= 166f; z += 5f) for (int az = -60; az <= 60; az += 5) for (int el = -35; el <= 35; el += 5)
        {
            var d = Vector3.Normalize(new Vector3(MathF.Sin(az * D2R) * MathF.Cos(el * D2R), -MathF.Cos(az * D2R) * MathF.Cos(el * D2R), MathF.Sin(el * D2R)));
            var o = new Vector3(x, YRA - 0.05f, z); total++; bool ok = true; float path = 0;
            foreach (var n in all)
            {
                var h = Get(n).Hits(o, d, 400); if (h.Count == 0) continue;
                if (n == "shell_front" && h.Count >= 2) { var p1 = o + d * h[0]; var p2 = o + d * h[1]; if (MathF.Abs(p1.Y - YFI) < 0.05f && MathF.Abs(p2.Y - YF) < 0.05f && h.Count == 2) { path = h[1] - h[0]; continue; } }
                ok = false; block[n] = block.GetValueOrDefault(n) + 1;
            }
            if (ok) { clear++; minPath = MathF.Min(minPath, path); maxPath = MathF.Max(maxPath, path); }
        }
        Console.WriteLine($"  {clear} of {total} rays pass only the flat window ({100.0 * clear / total:0.0} per cent); plastic in the way {minPath:0.00} to {maxPath:0.00} mm along the ray");
        foreach (var kv in block.OrderByDescending(k => k.Value)) Console.WriteLine($"  in the way: {kv.Key} on {kv.Value} rays");
        // which directions are blocked, as a grid
        Console.WriteLine("  across -60..60 (columns), up 35 at the top: . clear, # something other than the flat window in the way, from the face's middle");
        for (int el = 35; el >= -35; el -= 5) { var sb = new System.Text.StringBuilder($"  {el,4} "); for (int az = -60; az <= 60; az += 5) { var d = Vector3.Normalize(new Vector3(MathF.Sin(az * D2R) * MathF.Cos(el * D2R), -MathF.Cos(az * D2R) * MathF.Cos(el * D2R), MathF.Sin(el * D2R))); var o = new Vector3(0, YRA - 0.05f, 146); bool ok = true; foreach (var n in all) { var h = Get(n).Hits(o, d, 400); if (h.Count == 0) continue; if (n == "shell_front" && h.Count == 2 && MathF.Abs((o + d * h[0]).Y - YFI) < 0.05f && MathF.Abs((o + d * h[1]).Y - YF) < 0.05f) continue; ok = false; } sb.Append(ok ? '.' : '#'); } Console.WriteLine(sb); }
    }
    // what the ball looks through, at each pose
    {
        Console.WriteLine("== The ball's views at each pose: share of each view that a fixed or turning part covers ==");
        var poses = new (float p, float t)[] { (0, 0), (35, 0), (-35, 0), (0, 10), (0, 20), (0, 35), (0, -35), (35, 35), (-35, 35), (35, -35) };
        var views = new (string who, Vector3 o, float h, float v)[] { ("camera", new(-31, 0, 25), 33f, 20.5f), ("light", new(31, 0, 25), 22.5f, 22.5f), ("thermal", new(4.5f, 24, 30), 22.5f, 17.5f) };
        foreach (var vw in views)
        {
            var sb = new System.Text.StringBuilder($"  {vw.who,-8}");
            foreach (var (p, t) in poses)
            {
                var bm = BallM(p, t); var pm = PanM(p); Matrix4x4.Invert(pm, out var ipm); int hit = 0, n = 0;
                for (float a = -vw.h; a <= vw.h + 0.01f; a += vw.h / 6) for (float b = -vw.v; b <= vw.v + 0.01f; b += vw.v / 6)
                {
                    var dl = Vector3.Normalize(new Vector3(MathF.Tan(a * D2R), MathF.Tan(b * D2R), 1));
                    var o = Vector3.Transform(vw.o, bm); var d = Vector3.Normalize(Vector3.TransformNormal(dl, bm));
                    float bo = Vector3.Dot(o, d), c = o.LengthSquared() - 57.5f * 57.5f; float t0 = -bo + MathF.Sqrt(MathF.Max(0, bo * bo - c)); var o2 = o + d * t0; n++;
                    bool blocked = FIXED.Any(f => Get(f).Hits(o2, d, 3000).Count > 0) || PAN.Any(f => Get(f).Hits(Vector3.Transform(o2, ipm), Vector3.TransformNormal(d, ipm), 3000).Count > 0);
                    if (blocked) hit++;
                }
                sb.Append($" | {p:0}/{t:0}: {100 * hit / n}%");
            }
            Console.WriteLine(sb);
        }
        Console.WriteLine("  (turn/nod; nod up is positive; the cone is the lens's own, from the old check: camera 66 x 41, light 45, thermal 45 x 35)");
    }
    // the PIR's cone
    {
        Console.WriteLine("== The PIR's view: a 110 degree cone from the dome, share covered at each pose ==");
        var o = new Vector3(0, -53.4f - 9f, 100);
        foreach (var (p, t) in new (float, float)[] { (0, 0), (35, 35), (-35, -35), (0, -35), (0, 35) })
        {
            var pm = PanM(p); Matrix4x4.Invert(pm, out var ipm); var bm = BallM(p, t); Matrix4x4.Invert(bm, out var ibm); int hit = 0, n = 0; int down = 0;
            for (int a = -55; a <= 55; a += 5) for (int b = -55; b <= 55; b += 5)
            {
                if (a * a + b * b > 55 * 55) continue; var d = Vector3.Normalize(new Vector3(MathF.Tan(a * D2R), -1, MathF.Tan(b * D2R))); n++;
                bool bl = FIXED.Where(f => f != "pir_m").Any(f => Get(f).Hits(o, d, 3000).Count > 0) || PAN.Any(f => Get(f).Hits(Vector3.Transform(o, ipm), Vector3.TransformNormal(d, ipm), 3000).Count > 0) || BALL_OLD.Take(2).Any(f => Get(f).Hits(Vector3.Transform(o, ibm), Vector3.TransformNormal(d, ibm), 3000).Count > 0);
                if (bl) { hit++; if (b < -30) down++; }
            }
            Console.WriteLine($"  turn {p}, nod {t}: {100 * hit / n}% covered ({down} of those rays more than 30 degrees down)");
        }
    }
}

if (jobs.Contains("heat")) Heat.Run();
if (jobs.Contains("route")) Route.Run();
if (jobs.Contains("boxes")) foreach (var n in PRINTED) { var m = Get(n); var c = (m.Min + m.Max) / 2; Console.WriteLine($"[\"{n}\",{c.X:0.0},{c.Y:0.0},{m.Min.Z:0.0}],".Replace(",0", ",0").Replace(";", ",")); }
foreach (var j in jobs.Where(j => j.StartsWith("where:")))
{   // the deepest points of one part inside another, to find an overlap
    var q = j.Split(':'); Mesh A = Get(q[1]), B = Get(q[2]);
    var deep = S(q[1]).Select(p => (p, d: MathF.Sqrt(B.Dist2(p, 9)))).Where(x => x.d < 3 && B.Inside(x.p)).OrderByDescending(x => x.d).Take(5).ToList();
    deep.AddRange(S(q[2]).Select(p => (p, d: MathF.Sqrt(A.Dist2(p, 9)))).Where(x => x.d < 3 && A.Inside(x.p)).OrderByDescending(x => x.d).Take(5));
    foreach (var x in deep) Console.WriteLine($"  {q[1]} ~ {q[2]}: {x.d:0.00} deep at {x.p.X:0.0} {x.p.Y:0.0} {x.p.Z:0.0}");
}
foreach (var j in jobs.Where(j => j.StartsWith("probe:")))
{   // is one point inside a part, and where is the part's nearest surface
    var q = j.Split(':'); var m = Get(q[1]); var c = q[2].Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    var p = new Vector3(c[0], c[1], c[2]); float d = MathF.Sqrt(m.Dist2(p, out var near, 100));
    Console.WriteLine($"  {q[1]} at {q[2]}: inside {m.Inside(p)}, nearest surface {d:0.00} at {near.at.X:0.00} {near.at.Y:0.00} {near.at.Z:0.00} (r {MathF.Sqrt(near.at.X * near.at.X + near.at.Y * near.at.Y):0.00})");
}
