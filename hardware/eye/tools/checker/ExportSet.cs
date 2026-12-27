// Where each piece's export is, in either version, and whether it is there and stamped from the source beside it.
using System.Security.Cryptography;
namespace PipeCheck;

/// <summary>The exports one run reads: the version with brass inserts, or the one without, whose changed pieces it takes from no-insert/ by their own names.</summary>
sealed class ExportSet
{
    /// <summary>The ball's five sources, in the order ex.sh joins them for a ball piece's stamp.</summary>
    static readonly string[] BallSources = { "eye-draft.scad", "eye3-draft.scad", "eye4-draft.scad", "eye5-draft.scad", "eye6-draft.scad" };
    /// <summary>The ball's pieces go by number in b7/, and by a plain name in no-insert/.</summary>
    static readonly Dictionary<string, string> BallNames = new() { ["ball0"] = "ball_front", ["ball1"] = "ball_back", ["ball6"] = "ball_motor_cradle", ["ballcam_carrier"] = "ball_camera_carrier" };
    readonly string cut, ball, other; readonly Dictionary<string, string> swapped;
    public bool NoInsert { get; }
    public string Source { get; }
    public string PipeHash { get; }
    public string BallHash { get; }

    /// <summary>The device's folder, which print-files.txt names its files from.</summary>
    public string Eye { get; }

    /// <summary>Each swap is "file=another file", both from the device's folder: the run reads the second in the first's place, to prove that a wrong file is caught.</summary>
    public ExportSet(string cut, string ball, bool noInsert, IEnumerable<string> swaps)
    {
        this.cut = cut; this.ball = ball; NoInsert = noInsert; Eye = Path.GetFullPath(Path.Combine(cut, "..")); string eye = Eye; other = Path.Combine(eye, "no-insert");
        swapped = swaps.Select(s => s.Split('=')).ToDictionary(s => Path.GetFullPath(Path.Combine(eye, s[0])), s => Path.GetFullPath(Path.Combine(eye, s[1])), StringComparer.OrdinalIgnoreCase);
        Source = Path.Combine(eye, "pipe.scad"); PipeHash = HashOf(File.ReadAllBytes(Source));
        BallHash = HashOf(BallSources.SelectMany(f => File.ReadAllBytes(Path.Combine(eye, "ball", f))).ToArray());
    }

    static string HashOf(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    /// <summary>The first twelve digits of a file's own hash, which name its content in a run.</summary>
    public static string Short(string path) => HashOf(File.ReadAllBytes(path))[..12];
    /// <summary>The file read for this one: itself, or what this run swaps it for.</summary>
    public string Swapped(string path) => swapped.GetValueOrDefault(Path.GetFullPath(path), path);
    /// <summary>The file a piece is read from: its -no-insert export where this version has one, else the one both versions share.</summary>
    public string PathOf(string piece) => Swapped(OwnPathOf(piece));
    string OwnPathOf(string piece)
    {
        string changed = Path.Combine(other, BallNames.GetValueOrDefault(piece, piece) + "-no-insert.stl");
        if (NoInsert && File.Exists(changed)) return changed;
        return piece.StartsWith("ball") ? Path.Combine(ball, piece[4..] + ".stl") : Path.Combine(cut, piece + ".stl");
    }
    public string ScrewList => NoInsert ? Path.Combine(other, "fasteners-no-insert.echo") : Path.Combine(cut, "fasteners.echo");
    /// <summary>The pieces that differ without inserts. One that is missing would be read from the other version, so each must be there.</summary>
    static readonly string[] Changed = { "shell_front", "shell_back", "light_tray", "power_tray", "pi_bracket", "hood", "collar_back", "ball0", "ball1", "ball6", "ballcam_carrier" };

    /// <summary>A file's name from the device's folder, as print-files.txt writes it.</summary>
    public string NameOf(string piece) => Path.GetRelativePath(Eye, PathOf(piece)).Replace('\\', '/');
    readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> hashes = new();
    /// <summary>The hash a source has today, by its name in print-files.txt: a ball's source stands for all five.</summary>
    public string HashOfSource(string source) => source.StartsWith("ball/") ? BallHash : hashes.GetOrAdd(source, s => HashOf(File.ReadAllBytes(Path.Combine(Eye, s))));

    /// <summary>What is wrong with the exports: each one that is missing, unstamped, or stamped from another source. A print file no piece here is read from, the small prints' and the other version's, is looked at too.</summary>
    public (List<string> Missing, List<string> Stale) Faults(IEnumerable<string> pieces, IEnumerable<PrintFile> files, bool screws)
    {
        var missing = new List<string>(); var stale = new List<string>(); var all = pieces.Where(p => PathOf(p) == OwnPathOf(p)).Select(p => (Name: p, File: OwnPathOf(p), Hash: p.StartsWith("ball") ? BallHash : PipeHash)).ToList();
        if (NoInsert) missing.AddRange(Changed.Where(p => !OwnPathOf(p).EndsWith("-no-insert.stl")).Select(p => p + " (its -no-insert export)"));
        var read = all.Select(a => Path.GetFullPath(a.File)).ToHashSet(StringComparer.OrdinalIgnoreCase); if (screws) all.Add(("the screws' list", ScrewList, PipeHash));
        all.AddRange(files.Select(f => (f, At: Path.GetFullPath(Path.Combine(Eye, f.File)))).Where(x => !read.Contains(x.At) && Swapped(x.At) == x.At).Select(x => (x.f.File, x.At, HashOfSource(x.f.Source))));
        foreach (var (name, path, hash) in all)
        {
            string stamp = Path.ChangeExtension(path, ".src");
            if (!File.Exists(path)) missing.Add(name);
            else if (!File.Exists(stamp)) stale.Add(name + " (no stamp)");
            else if (File.ReadAllText(stamp).Trim() != hash) stale.Add(name);
        }
        return (missing, stale);
    }
}
