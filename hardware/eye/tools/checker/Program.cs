// The pipe's checks, run on the exported STLs. A check of a model: it proves nothing about a printed part.
using System.Numerics;
using System.Diagnostics;
using PipeCheck;
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture; System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Normal;
var po = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };
// a file that isn't whole stops the run by its name, wherever it is read. The run ends with 0 when it is clean, 1 with a fault, 2 when it was stopped, and 3 when it found none but clears nothing
AppDomain.CurrentDomain.UnhandledException += (_, e) => { var x = e.ExceptionObject is AggregateException a ? a.Flatten().InnerExceptions.FirstOrDefault(i => i is InvalidDataException) : e.ExceptionObject as InvalidDataException; if (x != null) { Console.WriteLine($"STOPPED: {x.Message}"); Environment.Exit(2); } };
if (args.Length < 3 || !File.Exists(Path.Combine(args[0], "..", "pipe.scad")) || !Directory.Exists(args[1])) { Console.WriteLine("STOPPED: give the cut folder, the b7 folder and at least one job"); return 2; }
string dir = args[0], b6 = args[1]; var jobs = args.Skip(2).ToHashSet();
// a word that is no job stops the run: passed over in silence, "no-inserts" read the other version, and "files" without its folder claimed a check that never ran
{
    var refused = jobs.Select(j => (Job: j, Why: Refusal(j))).Where(r => r.Why != null).Select(r => $"\"{r.Job}\" {r.Why}").ToList();
    if (jobs.Count(j => j.StartsWith("files:")) > 1) refused.Add("\"files:\" is given twice");
    if (jobs.Any(j => j.StartsWith("only:")) && (!jobs.Any(j => j.StartsWith("files:")) || jobs.Any(j => !(j.StartsWith("files:") || j.StartsWith("only:") || j.StartsWith("use:") || j is "no-insert" or "stale-ok")))) refused.Add("\"only:\" goes with the files job alone");
    if (jobs.All(j => j is "no-insert" or "stale-ok" || j.StartsWith("use:"))) refused.Add("no job is named");
    if (refused.Count > 0) { Console.WriteLine($"STOPPED: {string.Join("; ", refused)}"); return 2; }
    string Refusal(string j)
    {
        if (new[] { "no-insert", "stale-ok", "manifest", "solids", "static", "sweep", "slide", "rays", "gears", "heat", "route", "boxes", "fasteners", "holes", "stands" }.Contains(j)) return null;
        string head = j.Split(':')[0], rest = j.Contains(':') ? j[(head.Length + 1)..] : ""; var parts = rest.Split(':');
        return head switch
        {
            "files" => Directory.Exists(rest) ? null : "needs the folder tools/alone.sh drew into, as files:<folder>",
            "only" or "shells" => rest.Length > 0 ? null : "needs a name",
            "gap" or "where" => parts.Length == 2 && parts.All(p => p.Length > 0) ? null : "needs two pieces",
            "probe" => parts.Length == 2 && parts[1].Split(',') is { Length: 3 } at && at.All(n => float.TryParse(n, out float _)) ? null : "needs a piece and three numbers",
            "use" => rest.Split('=') is { Length: 2 } two && two.All(f => File.Exists(Path.Combine(dir, "..", f))) ? null : "needs two files that are there, as use:<file>=<another>",
            _ => "is no job",
        };
    }
}
// "no-insert" reads the version without brass inserts by its own names; every fault found is kept, and the run ends with 1 if there is one
// "use:file=another" reads another file in one's place, to see that a wrong one is caught; "only:name" reads just the print files whose names begin so
var ran = new List<string>(); var swaps = jobs.Where(j => j.StartsWith("use:")).Select(j => j[4..]).ToArray(); var exports = new ExportSet(dir, b6, jobs.Contains("no-insert"), swaps); var faults = new System.Collections.Concurrent.ConcurrentBag<string>();
const float D2R = MathF.PI / 180;
var M = new Dictionary<string, Mesh>();
Mesh Get(string n) { lock (M) { if (!M.TryGetValue(n, out var m)) { m = Mesh.Load(exports.PathOf(n), n); M[n] = m; } return m; } }

// every result carries the source's hash, so a result can always be matched to the model it came from; each run keeps the source it read, under runs/, by its hash
Console.WriteLine($"## source pipe.scad sha256 {exports.PipeHash}, the ball's sources {exports.BallHash}, the version {(exports.NoInsert ? "WITHOUT" : "with")} brass inserts; checker {ExportSet.Short(typeof(Mesh).Assembly.Location)}; run {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z; jobs {string.Join(" ", args.Skip(2).Select(j => j.StartsWith("files:") ? "files:" + Path.GetFileName(j.TrimEnd('/')) : j))}");   // the folder's name alone: a kept run holds no path of a person's computer
{ var rd = Path.GetFullPath(Path.Combine(dir, "..", "runs")); Directory.CreateDirectory(rd); var kp = Path.Combine(rd, exports.PipeHash[..16] + ".scad"); if (!File.Exists(kp)) File.Copy(exports.Source, kp); }
foreach (var s in swaps) Console.WriteLine($"## A TEST OF THE CHECKER, NOT OF THE PARTS: this run reads {s.Split('=')[1]} in the place of {s.Split('=')[0]}");
string[] SOFT = { "felt", "mic_seals", "pad_felt", "gland" };    // felt, foam and the TPU gland (N14 d): a squeeze is how they work, never a fault
bool Soft(string a, string b) => SOFT.Contains(a) || SOFT.Contains(b);
string[] FIXED_PRINTED = { "shell_front", "shell_back", "cap", "pan_plate", "radar_holder", "pir_holder", "speaker_holder", "light_tray", "power_tray", "pi_bracket", "mute_holder", "gland", "collar_front", "collar_back", "seam_plug", "cap_plug", "vent_low_blank", "vent_up_blank" };   // each opening's mesh cover has the same outside as its blank, so the blank stands for both, but in the files job, which sets the mesh covers in place too
string[] MESH_COVERS = { "vent_low_mesh", "vent_up_mesh" };
string[] FIXED_BOUGHT = { "radar_m", "radar_shield", "pir_m", "speaker_m", "mesh", "light_m", "power_m", "pi_stack_m", "mute_m", "mute_nut", "jack_m", "mic_seals", "pad_felt", "servo_pan", "pinion", "probe_m", "probe_lead_m", "vent_mesh", "usb_lead_m", "dc_lead_m" };   // the body's DS18B20 and its lead, the openings' insect mesh, and the two leads through the gland
string[] BENCH = { "bench_board_light", "bench_board_power", "bench_pi", "bench_radar", "bench_pir", "bench_yoke", "bench_turn" };
string[] PAN = { "hood", "pin_r", "pin_l", "cap_r", "cap_l", "hub_gear", "felt", "drain_mesh" };
string[] BALL_OLD = { "ball0", "ball1", "ball2", "ball3", "ball4", "ball5", "ball6", "ball7", "ball8", "ball9", "ball12", "ball13", "ball16", "ball17", "ball18", "ball19" };   // 19 is the end of the camera's ribbon and the room it needs to bend
string[] BALL_NEW = { "joint_carrier", "joint_board_m", "lens_sleeve", "ksd_screws", "plug_strip" };
string[] BALL = BALL_OLD.Concat(BALL_NEW).ToArray();
string[] FIXED = FIXED_PRINTED.Concat(FIXED_BOUGHT).ToArray();
string[] PRINTED = FIXED_PRINTED.Concat(new[] { "hood", "pin_r", "pin_l", "cap_r", "cap_l", "hub_gear", "pinion", "vent_low_mesh", "vent_up_mesh", "joint_carrier", "lens_sleeve", "plug_strip" }).Concat(BENCH).ToArray();
string[] BALL_PRINTED = { "ball0", "ball1", "ball6", "ball8", "ball13", "ball16", "ball17", "ballcam_carrier", "ballcam_cover", "ballair_holder" };   // the ball's printed pieces; the other numbers are bought parts, metal or drawings of several parts together

// a missing export stops the run, and so does one that isn't stamped from the source beside it, since every answer after it would be about another model. "stale-ok" lets a stale one through, for a look while drawing, and says so, and such a run clears nothing
// the files job looks at the stamp of every print file it reads, the small prints' and the other version's too. With "only" it reads just the files named, and leaves a neighbour with an old stamp out by name
var filesJob = jobs.FirstOrDefault(j => j.StartsWith("files:")); var only = jobs.Where(j => j.StartsWith("only:")).Select(j => j[5..]).ToArray(); int letThrough = 0; string[] leftOut = Array.Empty<string>();
var list = filesJob == null ? new List<PrintFile>() : PrintFiles.Read(Path.Combine(exports.Eye, "tools", "print-files.txt")); var every = list.Where(f => f.Beside == null).ToArray();
var own = every.Where(f => only.Length == 0 || only.Any(o => f.File.StartsWith(o))).ToArray();
foreach (var o in only.Where(o => !own.Any(f => f.File.StartsWith(o)))) { Console.WriteLine($"STOPPED: no print file's name begins with {o}"); return 2; }
{
    var pieces = PRINTED.Concat(FIXED_BOUGHT).Concat(PAN).Concat(BALL).Concat(new[] { "ballcam_carrier", "ballcam_cover", "ballair_holder" }).Distinct().ToArray();
    var (missing, stale) = only.Length == 0 ? exports.Faults(pieces, own, true) : exports.Faults(Array.Empty<string>(), own, false);
    if (only.Length > 0) { var (gone, old) = exports.Faults(pieces, Array.Empty<PrintFile>(), false); leftOut = gone.Concat(old).Select(n => n.Split(' ')[0]).ToArray(); }
    letThrough = stale.Count;
    Console.WriteLine(missing.Count + stale.Count == 0 ? $"## every one of {(only.Length > 0 ? $"the {own.Length} print files named" : $"{pieces.Length} exports{(own.Length > 0 ? $", the {own.Length} print files" : "")} and the screws' list")} is there and stamped from these sources" : $"## MISSING: {(missing.Count == 0 ? "none" : string.Join(", ", missing))}; STALE: {(stale.Count == 0 ? "none" : string.Join(", ", stale))}");
    if (missing.Count > 0 || stale.Count > 0 && !jobs.Contains("stale-ok")) { Console.WriteLine("STOPPED: export these again (tools/ex.sh) before checking anything"); return 2; }
    if (jobs.Contains("manifest")) foreach (var n in pieces) Console.WriteLine($"##   {n}: {Path.GetFileName(exports.PathOf(n))} {ExportSet.Short(exports.PathOf(n))}");
}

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
string FP(string a, string b, float g) => g < 0 && Soft(a, b) ? $"soft, squeezed {-g:0.00}" : F(g);
var I = Matrix4x4.Identity;

string Fit(float[] s) { // N14(e): s sorted; lying on its two smallest sides first
    var ok = new List<string>(); if (s[0] <= 220 && s[1] <= 220 && s[2] <= 250) ok.Add("standing"); if (s[0] <= 220 && s[2] <= 220 && s[1] <= 250) ok.Add("on its side"); if (s[1] <= 220 && s[2] <= 220) ok.Add("lying flat");
    return ok.Count == 0 ? "NO" : string.Join("/", ok); }
if (jobs.Contains("solids"))
{   ran.Add("solids");
    Console.WriteLine("== Each printed piece: separate solids, size, bed, volume, print time estimate (no slicer: volume model) ==");
    Console.WriteLine("piece | solids | size x y z mm | fits a 220 x 220 bed, 250 high (the height assumed) |  volume cm3 | plastic cm3 | grams ASA | hours (estimate)");
    double tot = 0, totg = 0;
    foreach (var n in PRINTED.Concat(BALL_PRINTED))
    {
        var m = Get(n); if (m.Shells() != 1) faults.Add($"{n} ({exports.NameOf(n)}): {m.Shells()} separate solids, and a printed piece must be 1"); var d = m.Max - m.Min; var s = new[] { d.X, d.Y, d.Z }.OrderBy(x => x).ToArray();
        double v = m.Volume() / 1000, a = m.Area(); double shell = Math.Min(v * 1000, a * 0.9); double plastic = (shell + 0.2 * (v * 1000 - shell)) / 1000;
        double hours = (plastic * 1000 / 5.0 + 300) / 3600 * 1.25; tot += hours; totg += plastic * 1.07;
        Console.WriteLine($"{n} | {m.Shells()} | {d.X:0} x {d.Y:0} x {d.Z:0} | {Fit(s)} | {v:0.0} | {plastic:0.0} | {plastic * 1.07:0} | {hours:0.0}");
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
    foreach (var r in res.OrderBy(r => r.Item3)) if (r.Item3 < 1.0f) Console.WriteLine($"{r.Item1} ~ {r.Item2}: {FP(r.Item1, r.Item2, r.Item3)}");
    Console.WriteLine("== The pipe turned in its open collar, every 5 degrees all the way round: what stands out of its back against the wall arm ==");
    foreach (var n in new[] { "vent_low_blank", "vent_up_blank", "shell_back", "mute_m", "mute_nut", "gland" })
    {
        var worst = Enumerable.Range(0, 72).AsParallel().Select(k => (Turn: k * 5f, G: Gap(n, Matrix4x4.CreateRotationZ(k * 5 * D2R), "collar_back", I, 6))).OrderBy(x => x.G).First();
        Console.WriteLine($"  {n} ~ collar_back: least {FP(n, "collar_back", worst.G)} at a turn of {worst.Turn:0}");
    }
    Console.WriteLine("== The turning parts against each other, and the pins against the ball, at rest ==");
    { var tp = new List<(string, string)>(); for (int i = 0; i < PAN.Length; i++) for (int j = i + 1; j < PAN.Length; j++) tp.Add((PAN[i], PAN[j])); var tr = new (string, string, float)[tp.Count]; Parallel.For(0, tp.Count, po, k => tr[k] = (tp[k].Item1, tp[k].Item2, BoxesNear(tp[k].Item1, I, tp[k].Item2, I, 1) ? Gap(tp[k].Item1, I, tp[k].Item2, I, 3) : 6)); foreach (var r in tr.OrderBy(r => r.Item3)) if (r.Item3 < 1.0f) Console.WriteLine($"{r.Item1} ~ {r.Item2}: {FP(r.Item1, r.Item2, r.Item3)}"); }
    Console.WriteLine("== Inside the ball: the new pieces against draft 0.6's ==");
    var bp = new List<(string, string)>();
    foreach (var a in new[]{"ball0","ball2","ball3"}) foreach (var b in BALL_OLD) if (a != b && !bp.Contains((b, a))) bp.Add((a, b));
    foreach (var a in BALL_NEW) foreach (var b in BALL) if (a != b && string.CompareOrdinal(a, b) < 0 || (BALL_OLD.Contains(b))) if (a != b && BoxesNear(a, I, b, I, 1)) bp.Add((a, b));
    var br = new (string, string, float)[bp.Count];
    Parallel.For(0, bp.Count, po, k => br[k] = (bp[k].Item1, bp[k].Item2, Gap(bp[k].Item1, I, bp[k].Item2, I, 3)));
    foreach (var r in br.OrderBy(r => r.Item3)) if (r.Item3 < 1.0f) Console.WriteLine($"{r.Item1} ~ {r.Item2}: {FP(r.Item1, r.Item2, r.Item3)}");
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
    foreach (var pr in pairs.Select(pr => (pr, g: tilts.Select(t => (t, g: gaps[(pr.Item1, pr.Item2, t)])).OrderBy(x => x.g).First())).OrderBy(x => x.g.g)) if (pr.g.g < 3) Console.WriteLine($"  {pr.pr.Item1} ~ {pr.pr.Item2}: least {FP(pr.pr.Item1, pr.pr.Item2, pr.g.g)} at nod {pr.g.t:0.0}");
    foreach (var lim in new[] { 35f, 40f }) { var w = gaps.Where(k => MathF.Abs(k.Key.Item3) <= lim && !(k.Key.Item1 == "ball7" && k.Key.Item2 == "pin_l")).OrderBy(k => k.Value).First(); Console.WriteLine($"  within +-{lim}: least {F(w.Value)} ({w.Key.Item1} ~ {w.Key.Item2} at nod {w.Key.Item3}), the nodding motor and its horn on the left pin left out, the horn being screwed to the pin"); }

    Console.WriteLine("== The turning end against the fixed parts, -45 to 45 degrees in half degrees ==");
    var pp = new List<(string, string)>(); foreach (var a in PAN) foreach (var b in FIXED) if (!(a == "hub_gear" && b == "pinion")) pp.Add((a, b));
    var pans = Enumerable.Range(0, 181).Select(i => -45f + i * 0.5f).ToArray();
    var pw = new Dictionary<(string, string), (float g, float p, float g35)>(); var lk = new object();
    var pg = new System.Collections.Concurrent.ConcurrentDictionary<(string, string, float), float>(); foreach (var n in FIXED) S(n);
    Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create((from pr in pp from p in pans select (pr, p)).ToArray(), true), po, w => { var m = PanM(w.p); pg[(w.pr.Item1, w.pr.Item2, w.p)] = BoxesNear(w.pr.Item1, m, w.pr.Item2, I, 6) ? Gap(w.pr.Item1, m, w.pr.Item2, I) : 6; });
    foreach (var pr in pp) { var all = pans.Select(p => (p, g: pg[(pr.Item1, pr.Item2, p)])).ToArray(); var mn = all.OrderBy(x => x.g).First(); pw[pr] = (mn.g, mn.p, all.Where(x => MathF.Abs(x.p) <= 35).Min(x => x.g)); }
    foreach (var kv in pw.OrderBy(k => k.Value.g)) if (kv.Value.g < 3) Console.WriteLine($"  {kv.Key.Item1} ~ {kv.Key.Item2}: least {FP(kv.Key.Item1, kv.Key.Item2, kv.Value.g)} at turn {kv.Value.p:0.0}; within +-35: {FP(kv.Key.Item1, kv.Key.Item2, kv.Value.g35)}");
    // the two gears turning together: the hub gear by -p, the pinion about its own shaft by +2p (18 to 36 teeth); the least gap is the play left between the teeth
    if (jobs.Contains("sweep")) { var c = new Vector3(33.9f * MathF.Cos(45 * D2R), 33.9f * MathF.Sin(45 * D2R), 0); float gl = 9, gp = 0; var gs = Enumerable.Range(0, 161).Select(i => -40f + i * 0.5f).ToArray(); var gr = new float[gs.Length];
      Parallel.For(0, gs.Length, po, i => { var mp = Matrix4x4.CreateTranslation(-c) * Matrix4x4.CreateRotationZ(2 * gs[i] * D2R) * Matrix4x4.CreateTranslation(c); gr[i] = Gap("pinion", mp, "hub_gear", PanM(gs[i]), 2); });
      for (int i = 0; i < gs.Length; i++) if (gr[i] < gl) { gl = gr[i]; gp = gs[i]; }
      Console.WriteLine($"  the gears in mesh, turned together -40 to 40: least gap between the teeth {F(gl)} at turn {gp:0.0}, most {gr.Max():0.00}; at rest {gr[80]:0.00}"); }
    // the stop: first touch of the hub gear's tab on the plate's posts each way. Since 0.9 (N5) the gear rests on the plate's boss,
    // so it is lifted 0.3 off that thrust face here, which reads every other contact with the plate and leaves the face out
    var lift = Matrix4x4.CreateTranslation(0, 0, 0.3f);
    if (jobs.Contains("sweep")) { float lw = 9; foreach (var p in Enumerable.Range(0, 141).Select(i => -35f + i * 0.5f)) lw = MathF.Min(lw, Gap("hub_gear", lift * PanM(p), "pan_plate", I, 3)); Console.WriteLine($"  hub_gear ~ pan_plate, the gear lifted 0.3 off its thrust face, within +-35: least {F(lw)} (the face itself is the intended contact)"); }
    foreach (var sgn in new[] { 1, -1 }) { float hit = float.NaN; for (float p = 0; p <= 60; p += 0.25f) { if (Gap("hub_gear", lift * PanM(sgn * p), "pan_plate", I, 1) <= 0.0f) { hit = p; break; } } Console.WriteLine($"  the stop meets its post at turn {(sgn > 0 ? "+" : "-")}{hit:0.00}"); }
}

if (jobs.Contains("slide"))
{
    Console.WriteLine("== Each part slid out along its way in, against what is already there (least gap along the way after the first 0.5 mm) ==");
    var back = new[] { "shell_back", "mic_seals" };
    var steps = new (string what, string[] parts, Vector3 dir, float len, string[] against)[] {
        ("mute switch and holder, its outside nut off first, in out of the back shell", new[]{"mute_holder","mute_m"}, -Vector3.UnitY, 20, back),
        ("24 V socket, up out of its collar (it goes in from the top, before the cap)", new[]{"jack_m"}, Vector3.UnitZ, 70, back.Concat(new[]{"mute_holder","mute_m"}).ToArray()),
        ("light tray with its board", new[]{"light_tray","light_m"}, -Vector3.UnitY, 80, back.Concat(new[]{"mute_holder","mute_m","jack_m"}).ToArray()),
        ("power tray with its board", new[]{"power_tray","power_m"}, -Vector3.UnitY, 80, back.Concat(new[]{"mute_holder","mute_m","jack_m","light_tray","light_m"}).ToArray()),
        ("Pi bracket with its stack (the motor probe's lead unplugged at its socket)", new[]{"pi_bracket","pi_stack_m"}, -Vector3.UnitY, 80, back.Concat(new[]{"mute_holder","mute_m","jack_m","light_tray","light_m","power_tray","power_m"}).ToArray()),
        ("plate, motor, gears and turning end as one, with the motor probe (its lead unplugged, left tied to the back shell)", new[]{"pan_plate","servo_pan","pinion","hub_gear","hood","felt","drain_mesh","probe_m"}, -Vector3.UnitY, 90, back.Concat(new[]{"mute_holder","mute_m","jack_m","light_tray","light_m","power_tray","power_m","pi_bracket","pi_stack_m"}).ToArray()),
        ("radar and holder, with its shield, into the front shell", new[]{"radar_holder","radar_m","radar_shield"}, Vector3.UnitY, 30, new[]{"shell_front"}),
        ("radar board, out of its holder to the right (its silicone dab cut first)", new[]{"radar_m"}, Vector3.UnitX, 30, new[]{"radar_holder"}),
        ("hub gear, up off the hub (its two screws out)", new[]{"hub_gear"}, Vector3.UnitZ, 25, new[]{"hood","pan_plate","pinion","servo_pan"}),
        ("turning end with its felt, down out of the plate and the back shell's ring (gear off; P2)", new[]{"hood","pin_r","pin_l","cap_r","cap_l","felt","drain_mesh"}, -Vector3.UnitZ, 60, new[]{"pan_plate","servo_pan","pinion","shell_back"}),
        ("PIR and holder", new[]{"pir_holder","pir_m"}, Vector3.UnitY, 30, new[]{"shell_front","radar_holder","radar_m"}),
        ("speaker, holder and mesh", new[]{"speaker_holder","speaker_m","mesh"}, Vector3.UnitY, 40, new[]{"shell_front","radar_holder","radar_m","pir_holder","pir_m"}),
        ("front shell with all its parts, off the back", new[]{"shell_front","radar_holder","radar_m","pir_holder","pir_m","speaker_holder","speaker_m","mesh"}, -Vector3.UnitY, 90, back.Concat(new[]{"mute_holder","mute_m","jack_m","light_tray","light_m","power_tray","power_m","pi_bracket","pi_stack_m","pan_plate","servo_pan","pinion","hub_gear","hood","felt"}).ToArray()),
        ("cap, up, its three plugs out first", new[]{"cap"}, Vector3.UnitZ, 40, FIXED.Except(new[]{"cap","collar_front","collar_back","cap_plug"}).ToArray()),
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
        float least = 6; string who = ""; float at = 0; float sq = 6; string swho = "";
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
            lock (lk) { if (Soft(pr.a, pr.b)) { if (g < sq) { sq = g; swho = $"{pr.a} ~ {pr.b}"; } } else if (g < least) { least = g; who = $"{pr.a} ~ {pr.b}"; at = s; } }
        });
        Console.WriteLine($"  {st.what}: {(least < -0.1f ? "BLOCKED" : "free")}, least {F(least)} ({who} at {at:0.0} mm){(sq < 0 ? $"; soft parts squeezed up to {-sq:0.00} ({swho})" : "")}");
    }
}

if (jobs.Contains("rays"))
{
    var all = FIXED.Concat(PAN).ToArray();
    // the radar: from its face, 60 degrees each way across and 35 up and down; the only thing allowed in the way is the flat window
    {
        Console.WriteLine("== The radar's view, the board leaning 1.5 degrees down in its holder: rays from the aerials' face, 60 degrees each way, 35 up and down of the board's own normal ==");
        const float YRA = -37.1f, YFI = -49.5f, YF = -53.4f, ZRC = 146f; const float RT = 1.5f; var tilt = Matrix4x4.CreateRotationX(RT * D2R);
        Vector3 Face(float x, float z) => new Vector3(0, YRA, ZRC) + Vector3.Transform(new Vector3(x, -0.05f, z - ZRC), tilt);
        Vector3 Dir(float az, float el) => Vector3.TransformNormal(Vector3.Normalize(new Vector3(MathF.Sin(az * D2R) * MathF.Cos(el * D2R), -MathF.Cos(az * D2R) * MathF.Cos(el * D2R), MathF.Sin(el * D2R))), tilt); int total = 0, clear = 0; float minPath = 99, maxPath = 0; var block = new Dictionary<string, int>();
        for (float x = -6f; x <= 6f; x += 3f) for (float z = 126f; z <= 166f; z += 5f) for (int az = -60; az <= 60; az += 5) for (int el = -35; el <= 35; el += 5)
        {
            var d = Dir(az, el);
            var o = Face(x, z); total++; bool ok = true; float path = 0;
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
        for (int el = 35; el >= -35; el -= 5) { var sb = new System.Text.StringBuilder($"  {el,4} "); for (int az = -60; az <= 60; az += 5) { var d = Dir(az, el); var o = Face(0, ZRC); bool ok = true; foreach (var n in all) { var h = Get(n).Hits(o, d, 400); if (h.Count == 0) continue; if (n == "shell_front" && h.Count == 2 && MathF.Abs((o + d * h[0]).Y - YFI) < 0.05f && MathF.Abs((o + d * h[1]).Y - YF) < 0.05f) continue; ok = false; } sb.Append(ok ? '.' : '#'); } Console.WriteLine(sb); }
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

if (jobs.Contains("gears") && !jobs.Contains("sweep"))
{ Console.WriteLine("== The gears alone ==");
  var c = new Vector3(33.9f * MathF.Cos(45 * D2R), 33.9f * MathF.Sin(45 * D2R), 0); var gs = Enumerable.Range(0, 161).Select(i => -40f + i * 0.5f).ToArray(); var gr = new float[gs.Length];
  Parallel.For(0, gs.Length, po, i => { var mp = Matrix4x4.CreateTranslation(-c) * Matrix4x4.CreateRotationZ(2 * gs[i] * D2R) * Matrix4x4.CreateTranslation(c); gr[i] = Gap("pinion", mp, "hub_gear", PanM(gs[i]), 2); });
  Console.WriteLine($"  the gears in mesh, turned together -40 to 40: least gap between the teeth {F(gr.Min())} at turn {gs[Array.IndexOf(gr, gr.Min())]:0.0}, most {gr.Max():0.00}; at rest {gr[80]:0.00}"); }
if (jobs.Contains("heat")) Heat.Run();
if (jobs.Contains("route")) Route.Run(dir);
if (jobs.Contains("boxes")) foreach (var n in PRINTED) { var m = Get(n); var c = (m.Min + m.Max) / 2; Console.WriteLine($"[\"{n}\",{c.X:0.0},{c.Y:0.0},{m.Min.Z:0.0}],".Replace(",0", ",0").Replace(";", ",")); }
foreach (var j in jobs.Where(j => j.StartsWith("probe:")))
{   // is one point inside a part, and where is the part's nearest surface
    var q = j.Split(':'); var m = Get(q[1]); var c = q[2].Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    var p = new Vector3(c[0], c[1], c[2]); float d = MathF.Sqrt(m.Dist2(p, out var near, 100));
    Console.WriteLine($"  {q[1]} at {q[2]}: inside {m.Inside(p)}, nearest surface {d:0.00} at {near.at.X:0.00} {near.at.Y:0.00} {near.at.Z:0.00} (r {MathF.Sqrt(near.at.X * near.at.X + near.at.Y * near.at.Y):0.00})");
}
if (jobs.Contains("fasteners"))
{   ran.Add("fasteners");   // every screw from pipe.scad's table: its shank must lie in holes and gaps from its head to its tip, the hole must go on past
    // the tip, its head must sit clear, and a 3 mm driver must reach it along its axis with the named parts taken off
    Console.WriteLine("== Each screw: its way through its holes, the hole's depth past its tip, its head, and the driver's way ==");
    var ALL = FIXED.Concat(PAN).ToArray(); var FRONT = new[] { "shell_front", "radar_holder", "radar_m", "radar_shield", "pir_holder", "pir_m", "speaker_holder", "speaker_m", "mesh", "collar_front" };
    string? InAny(Vector3 p, IEnumerable<string> parts) { foreach (var n in parts) { var m = Get(n); if (p.X < m.Min.X || p.Y < m.Min.Y || p.Z < m.Min.Z || p.X > m.Max.X || p.Y > m.Max.Y || p.Z > m.Max.Z) continue; if (m.Inside(p)) return n; } return null; }
    var lines = File.ReadAllLines(exports.ScrewList).Where(l => l.Contains("F = [")).ToArray();
    var rows = new string[lines.Length];
    Parallel.For(0, lines.Length, po, k =>
    {
        var t = lines[k][(lines[k].IndexOf('[') + 1)..lines[k].LastIndexOf(']')];
        var q = System.Text.RegularExpressions.Regex.Matches(t, "\"[^\"]*\"|\\[[^\\]]*\\]|[-0-9.e]+").Select(x => x.Value).ToArray();
        string name = q[0].Trim('"'); Vector3 V(string s) { var c = s.Trim('[', ']').Split(',').Select(x => float.Parse(x)).ToArray(); return new Vector3(c[0], c[1], c[2]); }
        var seat = V(q[1]); var dirv = Vector3.Normalize(V(q[2])); float L = float.Parse(q[3]); string kind = q[4].Trim('"'), rem = q[5].Trim('"'); float shut = q.Length > 6 ? float.Parse(q[6]) : 0;
        var present = rem == "FRONT_ONLY" ? FRONT : rem.StartsWith("ALL_BUT ") ? rem[8..].Split(' ') : ALL.Except(rem.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToArray();
        string path = "clear"; for (float d = 0.15f; d <= L - 0.1f; d += 0.25f) { var hit = InAny(seat + dirv * d, ALL); if (hit != null) { path = $"RUNS INTO {hit} at {d:0.0}"; break; } }
        // what holds the screw, along its length: plastic at 1.25 is its own thread in a pilot, at 1.52 a clearance hole, at 1.75 an insert's seat
        float thr = 0, clr = 0, ins = 0, open = 0; { var u0 = Vector3.Normalize(Vector3.Cross(dirv, MathF.Abs(dirv.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX)); var v0 = Vector3.Cross(dirv, u0);
          bool Ring(Vector3 c, float r) { int k2 = 0; for (int a = 0; a < 8; a++) if (InAny(c + (u0 * MathF.Cos(a * MathF.PI / 4) + v0 * MathF.Sin(a * MathF.PI / 4)) * r, ALL) != null) k2++; return k2 >= 6; }
          for (float d = 0.125f; d < L; d += 0.25f) { var c = seat + dirv * d; if (Ring(c, 1.25f)) thr += 0.25f; else if (Ring(c, 1.52f)) clr += 0.25f; else if (Ring(c, 1.75f)) ins += 0.25f; else open += 0.25f; } }
        string held = $"own thread {thr:0.0}, insert seat {ins:0.0}, clearance {clr:0.0}, open {open:0.0}";
        // N14(c): the hole's end past the tip, open and with the joint shut, and the wall behind the hole's end to the next cavity
        string spare = kind.Contains("plug") ? "into the wall" : "THROUGH: no end within 10";
        if (!kind.Contains("plug")) for (float d = L; d <= L + 10; d += 0.05f) if (InAny(seat + dirv * d, ALL) != null)
        { float e = d - L, w = 10; for (float d2 = d; d2 <= d + 10; d2 += 0.05f) if (InAny(seat + dirv * d2, ALL) == null) { w = d2 - d; break; }
          // N14b: the end face sampled at its edge too, 1.0 off the axis at eight places, each followed to its own end and through the wall behind it
          var pu = Vector3.Normalize(Vector3.Cross(dirv, MathF.Abs(dirv.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX)); var pv = Vector3.Cross(dirv, pu); float we = 10;
          for (int a = 0; a < 8; a++) { var o = (pu * MathF.Cos(a * MathF.PI / 4) + pv * MathF.Sin(a * MathF.PI / 4)) * 1.0f; float s0 = -1; for (float d3 = L - 1; d3 <= L + 10; d3 += 0.05f) if (InAny(seat + o + dirv * d3, ALL) != null) { s0 = d3; break; } if (s0 < 0) continue; for (float d4 = s0; d4 <= s0 + 10; d4 += 0.05f) if (InAny(seat + o + dirv * d4, ALL) == null) { we = MathF.Min(we, d4 - s0); break; } }
          spare = $"{e:0.0}" + (shut > 0 ? $", shut {e - shut:0.0}{(e - shut < 0.2f ? " BOTTOMS OUT" : "")}" : "") + $"; wall behind it {(w >= 10 ? "over 10" : w.ToString("0.0"))} on the axis, {(we >= 10 ? "over 10" : we.ToString("0.0"))} at the end face's edge{(MathF.Min(w, we) < 1.0f ? " THIN" : "")}"; break; }
        var u = Vector3.Normalize(Vector3.Cross(dirv, MathF.Abs(dirv.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX)); var v = Vector3.Cross(dirv, u);
        string head = "clear"; for (int a = 0; a < 12 && head == "clear"; a++) { var o = (u * MathF.Cos(a * MathF.PI / 6) + v * MathF.Sin(a * MathF.PI / 6)) * 2.25f; foreach (var h in new[] { 0.3f, 1.4f }) { var hit = InAny(seat - dirv * h + o, ALL); if (hit != null) { head = $"CLASHES with {hit}"; break; } } }
        string drv = "clear to 100"; for (float d = 2f; d <= 100 && drv.StartsWith("clear"); d += 0.5f) for (int a = -1; a < 6; a++) { var o = a < 0 ? Vector3.Zero : (u * MathF.Cos(a * MathF.PI / 3) + v * MathF.Sin(a * MathF.PI / 3)) * 1.5f; var hp = seat - dirv * d + o; var hit = hp.Y > 92f ? "the wall (y 92)" : InAny(hp, present); if (hit != null) { drv = $"meets {hit} at {d:0.0}"; break; } }
        rows[k] = $"  {name,-15} {kind,-36} at ({seat.X:0.0} {seat.Y:0.0} {seat.Z:0.0}): shank {path}; {held}; hole past the tip {spare}; head {head}; driver {drv}{(rem.Length > 0 ? $" (with {(rem == "FRONT_ONLY" ? "the front shell lying apart" : rem.StartsWith("ALL_BUT") ? "only " + rem[8..] + " on the wall" : rem + " off")})" : "")}";
    });
    foreach (var r in rows) { Console.WriteLine(r); if (r.Contains("RUNS INTO") || r.Contains("CLASHES") || r.Contains("BOTTOMS OUT")) faults.Add(r.Trim()); }
}
if (jobs.Contains("holes"))
{   ran.Add("holes");   // every screw of the pipe, the ball and the stands, its hole measured in the exports
    Console.WriteLine("== Every screw's hole, measured in the exports: what holds it, the room past its tip and the plastic round it ==");
    var holes = new Holes(Get); var screws = ScrewList.All(exports); var found = new (string Line, List<string> Faults)[screws.Count];
    Parallel.For(0, screws.Count, po, k => found[k] = holes.Follow(screws[k]));
    foreach (var (line, wrong) in found) { Console.WriteLine(line); foreach (var w in wrong) { Console.WriteLine($"      FAULT  {w}"); faults.Add($"{line.Split(':')[0].Trim()}: {w}"); } }
    Console.WriteLine($"  {screws.Count} screws followed. Not followed: the wall's six in their plugs, the motors' horns' screws, whose holes are MEASURE, and the bolts through the ball's metal, which hold no printed thread");
}
if (jobs.Contains("stands"))
{   ran.Add("stands");   // each bench stand with what it holds set on it: they must meet, a pin in its pocket with 0.2 of play, and not run into each other
    Console.WriteLine("== Each bench stand against what it holds ==");
    foreach (var (stand, holds) in StandList.All)
    {
        var gaps = holds.Select(h => (h.Piece, At: Gap(stand, Matrix4x4.Identity, h.Piece, h.At, 6))).ToArray();
        Console.WriteLine($"  {stand}: {string.Join(", ", gaps.Select(g => $"{g.Piece} {FP(stand, g.Piece, g.At)}"))}");
        foreach (var g in gaps.Where(g => g.At < -0.02f && !Soft(stand, g.Piece))) faults.Add($"{stand}: runs {-g.At:0.00} into {g.Piece}");
        if (gaps.All(g => g.At > 0.25f)) faults.Add($"{stand}: nothing it holds comes nearer than 0.25, the most play drawn in a stand");
    }
}
if (filesJob != null)
{   ran.Add("files");   // files:<folder> reads each print file itself, against its piece drawn alone by tools/alone.sh into that folder, and then sets it among its neighbours
    Console.WriteLine("== Each print file: one closed body, and the same shape as its piece drawn alone ==");
    var said = new (string Line, List<string> Faults)[own.Length];
    float Between(Mesh a, Mesh b) { string x = $"file {Guid.NewGuid()}", y = $"beside {x}"; lock (M) { M[x] = a; M[y] = b; } return Gap(x, I, y, I, 6); }
    Parallel.For(0, own.Length, po, k => said[k] = PrintFiles.Compare(exports.Swapped(Path.Combine(exports.Eye, own[k].File)), filesJob[6..], own[k], list.Where(f => f.Beside != null && f.File == own[k].File), exports.HashOfSource, Between));
    foreach (var ((line, wrong), f) in said.Zip(own)) { Console.WriteLine(line); foreach (var w in wrong) { Console.WriteLine($"      FAULT  {w}"); faults.Add($"{f.File}: {w}"); } }
    var printed = PRINTED.Concat(BALL_PRINTED).Select(exports.NameOf).ToArray(); var listed = every.Select(f => f.File).ToHashSet();
    foreach (var p in printed.Where(p => !listed.Contains(p) && swaps.Length == 0)) { Console.WriteLine($"      FAULT  {p} is printed and isn't in print-files.txt"); faults.Add($"{p}: not in print-files.txt"); }
    Console.WriteLine($"  {own.Length} print files read{(only.Length > 0 ? $", of the {every.Length} there are" : "")}");

    Console.WriteLine("== Each printed piece's own file, set in its place among its neighbours ==");
    // the camera's carrier, its cover and the air sensor's holder are printed from files of their own, and numbers 4 and 18 draw them again round their boards. So the files take
    // those places here, and the camera is written from Raspberry Pi's drawing: its board 25 by 23.862 by 1.1, the block in front of it and the plug behind it
    var seat = Matrix4x4.CreateTranslation(-31, 0, 14.4f); var place = new Dictionary<string, Matrix4x4> { ["ballcam_carrier"] = seat, ["ballcam_cover"] = Matrix4x4.CreateTranslation(-31, 0, 12.3f) };
    foreach (var (n, lo, hi) in new[] { ("camera_board", new Vector3(-12.5f, -14.4f, 2.4f), new Vector3(12.5f, 9.462f, 3.5f)), ("camera_block", new Vector3(-5.4f, -5.4f, 3.5f), new Vector3(5.4f, 5.4f, 8.36f)), ("camera_plug", new Vector3(-9.8f, 3.75f, -0.4f), new Vector3(9.8f, 9.45f, 2.35f)) })
    { lock (M) M[n] = PrintFiles.Box(n, lo, hi); place[n] = seat; }
    var holders = new[] { "ballcam_carrier", "ballcam_cover", "ballair_holder" }; var inBall = BALL.Concat(holders).Concat(new[] { "camera_board", "camera_block", "camera_plug" }).ToArray();
    bool Redrawn(string a, string b) => a == "ball4" && (b is "ballcam_carrier" or "ballcam_cover" || b.StartsWith("camera_")) || a == "ball18" && b == "ballair_holder"
        || a == "ball12" && b == "ball17";     // the blank closes the thermal sensor's hole until the sensor comes, so the two are never in the ball together
    // a mesh cover and its blank take turns in one opening
    bool TakeTurns(string a, string b) => a.StartsWith("vent_") && a.EndsWith("_blank") && b == a.Replace("_blank", "_mesh");
    var body = FIXED.Concat(PAN).Concat(MESH_COVERS).ToArray(); var prints = PRINTED.Concat(BALL_PRINTED).ToHashSet(); var named = own.Select(f => f.File).ToHashSet(); var inPlace = BallM(0, 0);
    string Named(string n) => n.StartsWith("camera_") ? $"{n} (a box from its maker's drawing)" : $"{n} ({exports.NameOf(n)})";
    // a neighbour that can't be read is a fault of its own and is left out; one with an old stamp is left out by name in an "only" run
    var unread = new HashSet<string>(leftOut); foreach (var n in body.Concat(inBall).Distinct().Where(n => !unread.Contains(n)).ToArray()) try { Get(n); } catch (InvalidDataException e) { unread.Add(n); Console.WriteLine($"      FAULT  {e.Message}"); faults.Add($"{n}: {e.Message}"); }
    bool Wanted(string n) => prints.Contains(n) && (only.Length == 0 || named.Contains(exports.NameOf(n)));
    // the pipe's own parts, the ball's own in the ball's frame, and then the ball in its place among the pipe's, at rest
    var pairs = new List<(string A, Matrix4x4 AtA, string B, Matrix4x4 AtB)>(); int without = 0;
    void Add(string a, Matrix4x4 at, string b, Matrix4x4 bt) { if (!Wanted(a) && !Wanted(b) || Redrawn(a, b) || Redrawn(b, a) || TakeTurns(a, b)) return; if (unread.Contains(a) || unread.Contains(b)) without++; else if (BoxesNear(a, at, b, bt, 1)) pairs.Add((a, at, b, bt)); }
    for (int i = 0; i < body.Length; i++) for (int j = i + 1; j < body.Length; j++) Add(body[i], I, body[j], I);
    for (int i = 0; i < inBall.Length; i++) for (int j = i + 1; j < inBall.Length; j++) Add(inBall[i], place.GetValueOrDefault(inBall[i], I), inBall[j], place.GetValueOrDefault(inBall[j], I));
    int apart = pairs.Count; foreach (var a in inBall) foreach (var b in body) Add(a, place.GetValueOrDefault(a, I) * inPlace, b, I); apart = pairs.Count - apart;
    var found = new float[pairs.Count]; Parallel.For(0, pairs.Count, po, k => found[k] = Gap(pairs[k].A, pairs[k].AtA, pairs[k].B, pairs[k].AtB, 6));
    foreach (var ((a, _, b, _), g) in pairs.Zip(found).OrderBy(x => x.Second))
    {
        bool over = g < -PrintFiles.Touch, wrong = over && !Soft(a, b); if (over || holders.Contains(a) || holders.Contains(b)) Console.WriteLine($"  {a} ~ {b}: {FP(a, b, g)}");
        if (wrong) { Console.WriteLine($"      FAULT  {Named(a)} runs {-g:0.00} into {Named(b)}"); faults.Add($"{Named(a)}: runs {-g:0.00} into {Named(b)}"); }
    }
    Console.WriteLine($"  {pairs.Count} pairs with a printed piece whose boxes come within 1 mm, {apart} of them the ball against the pipe and the turning end; the lines above are every overlap and every soft squeeze over {PrintFiles.Touch:0.00}, and every pair of the three small holders");
    Console.WriteLine("  Not looked at here: any other pose than at rest, which is the sweep's; two bought parts against each other; a mesh cover against its own blank, and the thermal sensor against its blank, since only one is fitted; the ball's drawings 4 and 18 against the holders they draw again");
    var alone = own.Where(f => !printed.Contains(f.File)).Select(f => f.File).ToArray(); if (alone.Length > 0) Console.WriteLine($"  Compared with their drawings and not set in place, being small prints or the other version's: {string.Join(", ", alone)}");
    if (leftOut.Length > 0) Console.WriteLine($"  {without} pairs left out, for a neighbour whose own stamp is old: {string.Join(", ", leftOut)}");
}
// the least gap between two parts at rest, read up to 6 mm: gap:A:B
foreach (var j in jobs.Where(j => j.StartsWith("gap:"))) { var ab = j.Split(':'); Console.WriteLine($"  {ab[1]} ~ {ab[2]}: least gap at rest {F(Gap(ab[1], Matrix4x4.Identity, ab[2], Matrix4x4.Identity, 15))} (the gap is read up to 6)"); }
// where two parts run into each other at rest: where:A:B names the deepest places, each at least 4 from the ones before it
foreach (var ab in jobs.Where(j => j.StartsWith("where:")).Select(j => j.Split(':')))
{
    var deep = new[] { (Of: ab[1], In: ab[2]), (Of: ab[2], In: ab[1]) }.SelectMany(q => S(q.Of).AsParallel().Where(p => Get(q.In).Inside(p)).Select(p => (P: p, Deep: MathF.Sqrt(Get(q.In).Dist2(p, 100)), q.Of))).Where(x => x.Deep > 0.01f).OrderByDescending(x => x.Deep).ToList();
    var shown = new List<Vector3>(); Console.WriteLine($"  where {ab[1]} and {ab[2]} run into each other{(deep.Count == 0 ? ": nowhere by more than 0.01" : "")}");
    foreach (var x in deep) if (shown.Count < 8 && shown.All(q => Vector3.Distance(q, x.P) > 4)) { shown.Add(x.P); Console.WriteLine($"    {x.Deep:0.00} deep at {x.P.X:0.0} {x.P.Y:0.0} {x.P.Z:0.0}, {MathF.Atan2(x.P.Y, x.P.X) / D2R:0} degrees, {MathF.Sqrt(x.P.X * x.P.X + x.P.Y * x.P.Y):0.0} from the axis, a point of {x.Of}"); }
}
foreach (var j in jobs.Where(j => j.StartsWith("shells:")))
    foreach (var s in Get(j[7..]).ShellList()) Console.WriteLine($"  {j[7..]}: shell {s.lo.X:0.0},{s.lo.Y:0.0},{s.lo.Z:0.0} to {s.hi.X:0.0},{s.hi.Y:0.0},{s.hi.Z:0.0}, {s.vol / 1000:0.000} cm3");
// only these five jobs count faults; every other job's lines are for a person to read
// The last line says what the run is worth: with an old stamp let through, or a file read in another's place, it clears nothing, however clean it looks
foreach (var f in faults.Order()) Console.WriteLine($"  {f}");
string counted = string.Join(", ", ran) + (only.Length > 0 ? $", in {own.Length} of the {every.Length} print files" : ""), told = ran.Count == 0 ? "No job here counts faults: read the lines above" : faults.IsEmpty ? $"No fault counted by {counted}" : $"{faults.Count} FAULTS, counted by {counted}";
var worthless = new List<string>(); if (letThrough > 0) worthless.Add($"{letThrough} exports have an old stamp and stale-ok let them through"); if (swaps.Length > 0) worthless.Add("it read a file in another's place");
Console.WriteLine($"== {told}{(worthless.Count > 0 ? $". THIS RUN CLEARS NOTHING FOR PRINTING: {string.Join(", and ", worthless)}" : "")} ==");
return !faults.IsEmpty ? 1 : worthless.Count > 0 ? 3 : 0;
