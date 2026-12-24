using System.Globalization;

namespace Nagwag.Rules.Tests.Hardware;

/// <summary>
/// Reads each bench run folder under hardware/ and says, by path, where it breaks the layout the bench skill sets.
/// </summary>
internal static class BenchEvidenceRules
{
    /// <summary>The most a single file in a run may weigh.</summary>
    public const long MaxBytes = 5 * 1024 * 1024;

    /// <summary>The exact first line of a run's measurements.csv.</summary>
    public const string MeasurementsHeader = "case_id,repeat,utc,instrument,unit,expected,observed,deviation,verdict";

    /// <summary>What the rows of the Pi's own heat and memory are filed under.</summary>
    public const string VitalsCaseId = "pi-vitals";

    /// <summary>The instrument of the row that ends a run whose vitals were all kept.</summary>
    public const string VitalsEnded = "vitals ended";

    /// <summary>The verdict of a case that met its acceptance.</summary>
    public const string Passed = "Passed";

    private const string ReadmeName = "README.md";
    private const string TwinName = "twin-differences.md";
    private const string MeasurementsName = "measurements.csv";
    private const string RunDateFormat = "yyyy-MM-dd";
    private const int UtcColumn = 2;
    private const int ObservedColumn = 6;
    private const string Ld2410C = "LD2410C";
    private const char MoreWords = '…';

    private static readonly UnitRow RadarRow = new("Real radar our driver ran over", "none", Ld2410C, "LD2450");

    // What decision record 0004 asks each run to say while our driver can't read the LD2410C's settings itself.
    private static readonly UnitRow[] Ld2410CRows =
    [
        new("LD2410C's own settings", "not read by our driver"),
        new("LD2410C's Bluetooth", "on"),
        new("Commands our driver sent the LD2410C", "none"),
        new("Hi-Link's app during the run", "not opened", "opened: …"),
        new("Event flow", "pretend: …", "none: …")
    ];

    // The runs that are older than the radar row. This list never grows: a new run says which radar ran.
    private static readonly string[] RunsWithoutARadarRow =
    [
        "hardware/eye/bench/2026-12-20-camera-ir-and-colour",
        "hardware/eye/bench/2026-12-20-pir-radar-baseline",
        "hardware/eye/bench/2026-12-22-pi-bracket-and-stand-pla",
        "hardware/eye/bench/2026-12-22-pir-holder-pla"
    ];

    private static readonly string[] Headings = ["Unit", "Instruments", "Cases", "Not measured"];
    private static readonly string[] Verdicts = [Passed, "Failed", "Inconclusive", "Not run"];
    private static readonly string[] Allowed = [".jpg", ".png", ".csv", ".log", ".txt", ".gz", ".md", ".json"];
    private static readonly string[] Audio = [".wav", ".mp3", ".flac", ".opus", ".m4a"];
    private static readonly string[] Media = [".jpg", ".png", ".csv", ".log", ".txt", ".gz", ".json"];

    /// <summary>Every defect in every run folder below hardware/*/bench/, each led by its path.</summary>
    public static List<string> Find(string root)
    {
        string hardware = Path.Combine(root, "hardware");
        if (!Directory.Exists(hardware)) return [];

        return Directory.EnumerateDirectories(hardware)
            .Select(device => Path.Combine(device, "bench"))
            .Where(Directory.Exists)
            .SelectMany(Directory.EnumerateDirectories)
            .SelectMany(run => CheckRun(root, run))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// What a run's Cases table says of one case, named as its row's first cell is, letter for letter. A case with no
    /// row, or with more than one, has no verdict.
    /// </summary>
    internal static string? VerdictOf(string run, string caseId)
    {
        string readme = Path.Combine(run, ReadmeName);
        if (!File.Exists(readme)) return null;

        var rows = ReadTableRows(File.ReadAllLines(readme), "Cases");
        if (rows.Count == 0) return null;

        int verdict = Array.IndexOf(rows[0], "Verdict");
        var named = rows.Skip(1).Where(row => row[0] == caseId).ToList();
        return verdict >= 0 && named is [var only] && only.Length > verdict ? only[verdict] : null;
    }

    /// <summary>All the defects of one run folder.</summary>
    private static IEnumerable<string> CheckRun(string root, string run)
    {
        string at = RepositoryFiles.PathFromRoot(root, run);
        var findings = new List<string>();
        if (!HasRunName(Path.GetFileName(run))) findings.Add($"{at}: not named yyyy-MM-dd-slug");
        foreach (string required in new[] { ReadmeName, TwinName })
            if (!File.Exists(Path.Combine(run, required)))
                findings.Add($"{at}/{required}: missing");

        findings.AddRange(CheckFiles(root, run));
        findings.AddRange(CheckReadme(root, run));
        findings.AddRange(CheckMeasurements(root, run));
        return findings;
    }

    /// <summary>True for a real date, a dash, then a slug of lowercase letters, digits and single dashes.</summary>
    private static bool HasRunName(string name)
    {
        if (name.Length < RunDateFormat.Length + 2) return false;
        if (!DateOnly.TryParseExact(name[..RunDateFormat.Length], RunDateFormat, out _)) return false;
        if (name[RunDateFormat.Length] != '-') return false;

        string slug = name[(RunDateFormat.Length + 1)..];
        bool plain = slug.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-');
        return plain && !slug.StartsWith('-') && !slug.EndsWith('-') && !slug.Contains("--");
    }

    /// <summary>Extension, name, audio and size defects of every file in the run.</summary>
    private static IEnumerable<string> CheckFiles(string root, string run)
    {
        foreach (string file in RepositoryFiles.EnumerateFiles(run, "*"))
        {
            string at = RepositoryFiles.PathFromRoot(root, file);
            string name = Path.GetFileName(file);
            string extension = Path.GetExtension(name);
            if (Audio.Contains(extension, StringComparer.OrdinalIgnoreCase))
                yield return $"{at}: audio is never committed";
            else if (!Allowed.Contains(extension, StringComparer.OrdinalIgnoreCase))
                yield return $"{at}: extension {extension} is not allowed";

            if (name.Contains(' ')) yield return $"{at}: name has a space";
            if (new FileInfo(file).Length > MaxBytes) yield return $"{at}: over 5 MB";
        }
    }

    /// <summary>Heading, radar, verdict, evidence and file-naming defects of the run's README.</summary>
    private static IEnumerable<string> CheckReadme(string root, string run)
    {
        string readme = Path.Combine(run, ReadmeName);
        if (!File.Exists(readme)) return [];

        string at = RepositoryFiles.PathFromRoot(root, readme);
        string[] lines = File.ReadAllLines(readme);
        var findings = new List<string>();
        foreach (string heading in Headings.Where(h => !lines.Any(l => l.Trim() == $"## {h}")))
            findings.Add($"{at}: missing heading {heading}");

        bool older = RunsWithoutARadarRow.Contains(RepositoryFiles.PathFromRoot(root, run));
        if (!older) findings.AddRange(CheckRadar(at, lines));
        findings.AddRange(CheckCases(run, at, lines));
        findings.AddRange(CheckNamedFiles(run, at, string.Join('\n', lines)));
        return findings;
    }

    /// <summary>
    /// Every run says which real radar our driver ran over, or none, and one over the LD2410C says five things more.
    /// </summary>
    private static IEnumerable<string> CheckRadar(string at, string[] lines)
    {
        var rows = ReadTableRows(lines, "Unit");
        bool ranLd2410C = rows.Any(row => row is [var label, Ld2410C] && label == RadarRow.Label);
        UnitRow[] owed = ranLd2410C ? [RadarRow, .. Ld2410CRows] : [RadarRow];

        foreach (var row in owed)
            if (FindDefect(rows, row) is { } defect)
                yield return $"{at}: row '{row.Label}' {defect}";
    }

    /// <summary>What is wrong with a row the Unit section owes, or nothing.</summary>
    private static string? FindDefect(List<string[]> rows, UnitRow owed)
    {
        // The cells after the label are read as one, so a second value can't hide beside a valid one.
        var said = rows.Where(row => row[0] == owed.Label).Select(row => string.Join(" | ", row.Skip(1))).ToList();
        if (said is not [var only]) return $"stands {said.Count} times under Unit, not once";

        return owed.Allows(only) ? null : $"says '{only}', not '{string.Join("' or '", owed.Values)}'";
    }

    /// <summary>Each verdict is one of the four words, and a Passed one names an evidence file that is there.</summary>
    private static IEnumerable<string> CheckCases(string run, string at, string[] lines)
    {
        var rows = ReadTableRows(lines, "Cases");
        if (rows.Count == 0) yield break;

        int evidence = Array.IndexOf(rows[0], "Evidence");
        int verdict = Array.IndexOf(rows[0], "Verdict");
        if (evidence < 0 || verdict < 0) yield return $"{at}: Cases table has no Evidence and Verdict columns";
        if (evidence < 0 || verdict < 0) yield break;

        foreach (string[] row in rows.Skip(1).Where(r => r.Length > Math.Max(evidence, verdict)))
        {
            string said = row[verdict];
            if (!Verdicts.Contains(said)) yield return $"{at}: case {row[0]} verdict '{said}' is not one of the four";
            if (said != Passed) continue;

            var named = FindReferences(row[evidence], Allowed).ToList();
            if (named.Count == 0) yield return $"{at}: case {row[0]} is Passed with no evidence file";
            foreach (string missing in named.Where(n => !Resolve(run, n)))
                yield return $"{at}: case {row[0]} evidence {missing} does not exist";
        }
    }

    /// <summary>The table under one heading, header first, with the dashed line left out.</summary>
    private static List<string[]> ReadTableRows(string[] lines, string heading)
    {
        var rows = new List<string[]>();
        bool inside = false;
        foreach (string line in lines.Select(l => l.Trim()))
        {
            if (line.StartsWith("## ")) inside = line == $"## {heading}";
            if (!inside || !line.StartsWith('|')) continue;

            string[] cells = line.Trim('|').Split('|').Select(c => c.Trim()).ToArray();
            if (!cells.All(c => c.Length > 0 && c.All(ch => ch is '-' or ':'))) rows.Add(cells);
        }

        return rows;
    }

    /// <summary>Every file in photos/ and logs/ is named in the README, and every file it names is there.</summary>
    private static IEnumerable<string> CheckNamedFiles(string run, string at, string text)
    {
        foreach (string folder in new[] { "photos", "logs" })
        {
            string path = Path.Combine(run, folder);
            if (!Directory.Exists(path)) continue;
            foreach (string file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                if (!text.Contains(Path.GetFileName(file), StringComparison.Ordinal))
                    yield return $"{at}: does not name {folder}/{Path.GetFileName(file)}";
        }

        foreach (string named in FindReferences(text, Media).Where(n => !Resolve(run, n)))
            yield return $"{at}: names {named}, which does not exist";
    }

    /// <summary>The backticked file names in a text that end in one of these extensions.</summary>
    private static IEnumerable<string> FindReferences(string text, string[] extensions) =>
        text.Split('`').Where((_, index) => index % 2 == 1)
            .Where(token =>
                !token.Contains(' ') &&
                extensions.Contains(Path.GetExtension(token), StringComparer.OrdinalIgnoreCase));

    /// <summary>Whether a named file is in the run, in its photos/ or in its logs/.</summary>
    private static bool Resolve(string run, string named) =>
        new[] { run, Path.Combine(run, "photos"), Path.Combine(run, "logs") }
            .Any(folder => File.Exists(Path.Combine(folder, named)));

    /// <summary>
    /// The header must be exact, every row whole with a utc that ends in Z, and the last line ended. A run that began
    /// to follow the Pi's vitals says at its end that they ended, and that its heat was read at least once.
    /// </summary>
    private static IEnumerable<string> CheckMeasurements(string root, string run)
    {
        string csv = Path.Combine(run, MeasurementsName);
        if (!File.Exists(csv)) yield break;

        string at = RepositoryFiles.PathFromRoot(root, csv);
        string text = File.ReadAllText(csv);
        string[] lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        if (lines[0] != MeasurementsHeader) yield return $"{at}: header is not {MeasurementsHeader}";

        var rows = lines.Skip(1).Select((line, i) => (Cells: line.Split(','), Number: i + 2, IsEmpty: line.Length == 0))
            .Where(row => !row.IsEmpty)
            .ToList();
        foreach (var row in rows)
            if (FindRowDefect(row.Cells) is { } defect)
                yield return $"{at}: row {row.Number} {defect}";

        // Every whole row ends its line, so a file that doesn't was cut off while its last one was written.
        if (!text.EndsWith('\n')) yield return $"{at}: its last row is cut short";

        // The vitals write their last row after the last test, so with any other at the end they stopped before it.
        if (rows.All(row => row.Cells[0] != VitalsCaseId)) yield break;
        string[] last = rows[^1].Cells;
        if (last is not [_, _, _, VitalsEnded, ..])
            yield return $"{at}: has {VitalsCaseId} rows, and its last row isn't '{VitalsEnded}'";
        else if (FindRowDefect(last) is null && !IsAboveZero(last[ObservedColumn]))
            yield return $"{at}: has {VitalsCaseId} rows, and '{VitalsEnded}' says no heat was read";
    }

    /// <summary>Whether a cell counts at least something. An empty one doesn't.</summary>
    private static bool IsAboveZero(string cell) =>
        decimal.TryParse(cell, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal number) && number > 0;

    /// <summary>What is wrong with one row of the measurements, or nothing.</summary>
    private static string? FindRowDefect(string[] cells)
    {
        int whole = MeasurementsHeader.Split(',').Length;
        if (cells.Length != whole) return $"has {cells.Length} cells, not {whole}";

        return cells[UtcColumn].EndsWith('Z') ? null : "utc does not end in Z";
    }

    /// <summary>
    /// A row a run owes under Unit, and the values it may have, letter for letter. One that ends in … is only how it
    /// starts, and wants words after it.
    /// </summary>
    private sealed record UnitRow(string Label, params string[] Values)
    {
        /// <summary>Whether the row may say this.</summary>
        public bool Allows(string said) => Values.Any(value => value.EndsWith(MoreWords)
            ? said.StartsWith(value.TrimEnd(MoreWords), StringComparison.Ordinal)
            : said == value);
    }
}
