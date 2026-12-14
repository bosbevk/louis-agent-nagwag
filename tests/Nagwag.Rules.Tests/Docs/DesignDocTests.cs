namespace Nagwag.Rules.Tests.Docs;

/// <summary>
/// Keeps every project with code in src/ documented: its page in docs/projects/ opens by naming its kind of doc in
/// bold, and says in its first part which one kind of project it is. The kind is read from the page, never compared
/// with the code. Each rule is proved on a planted tree that breaks only it.
/// </summary>
public sealed class DesignDocTests
{
    private static readonly string[] DocKinds = ["Tutorial", "How-to", "Reference", "Explanation"];
    private static readonly string[] ProjectKinds = ["contracts library", "library", "program", "console tool"];
    private static readonly string[] Markers = ["is a ", "'s a "];

    private string _base = "";

    /// <summary>Chooses the folder a test may plant its tree in.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>Every project with code has a design doc that names its kinds; a failure names each fault.</summary>
    [Test]
    public void EveryProjectWithCode_HasItsDesignDoc() =>
        Assert.That(FindProblems(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>The scan finds the projects with code, so it can't pass by reading nothing.</summary>
    [Test]
    public void TheScan_FindsTheProjectsWithCode() =>
        Assert.That(FindProjectsWithCode(RepositoryFiles.FindRoot()).Count, Is.GreaterThanOrEqualTo(6));

    /// <summary>A whole page, with its quote and one project kind, breaks no rule.</summary>
    [Test]
    public void AWholePage_Passes()
    {
        PlantProject("Nagwag.Good", Page("Explanation", "It's a library. It holds a thing."));

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>A project with code and no page is named.</summary>
    [Test]
    public void AProjectWithoutAPage_IsNamed()
    {
        PlantProject("Nagwag.Lonely", page: null);

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { "src/Nagwag.Lonely: no docs/projects/Nagwag.Lonely.md" }));
    }

    /// <summary>A quote that names none of the four kinds of doc is named, and nothing else is wrong.</summary>
    [Test]
    public void AQuoteNamingNoKind_IsNamed()
    {
        PlantProject("Nagwag.Vague", Page("Note", "It's a program."));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { "docs/projects/Nagwag.Vague.md: the opening quote names no kind of doc in bold" }));
    }

    /// <summary>A page with no project kind in its first part is named, and nothing else is wrong.</summary>
    [Test]
    public void APageWithNoProjectKind_IsNamed()
    {
        PlantProject("Nagwag.Silent", Page("Reference", "It holds a thing."));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { "docs/projects/Nagwag.Silent.md: names no project kind in the first part" }));
    }

    /// <summary>A page that names two kinds before its first heading is named with both.</summary>
    [Test]
    public void APageNamingTwoKinds_IsNamed()
    {
        PlantProject("Nagwag.Double", Page("Explanation", "It's a library. It is a program too."));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[]
            {
                "docs/projects/Nagwag.Double.md: names two project kinds in the first part, library and program"
            }));
    }

    /// <summary>A contracts library is one kind, not a library and a contracts library.</summary>
    [Test]
    public void AContractsLibrary_IsOneKind()
    {
        PlantProject("Nagwag.Shared", Page("Explanation", "It's a contracts library. It holds names."));

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>A kind named only after the first heading is not read.</summary>
    [Test]
    public void AKindAfterTheFirstHeading_IsNotRead()
    {
        PlantProject("Nagwag.Late", Page("Explanation", "It holds a thing.\n\n## Purpose\n\nIt's a library."));

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { "docs/projects/Nagwag.Late.md: names no project kind in the first part" }));
    }

    /// <summary>A project folder with no C# file needs no page.</summary>
    [Test]
    public void AnEmptyProject_NeedsNoPage()
    {
        Plant("src/Nagwag.Empty/Nagwag.Empty.csproj", "<Project />");
        Plant("src/Nagwag.Built/obj/Generated.cs", "class Generated;");

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>Each fault of each project with code, as its path and what is wrong.</summary>
    private static List<string> FindProblems(string root) =>
        FindProjectsWithCode(root).SelectMany(name => ProblemsOf(root, name)).ToList();

    /// <summary>The folders of src/ that hold at least one C# file outside bin and obj, by name.</summary>
    private static List<string> FindProjectsWithCode(string root)
    {
        var source = new DirectoryInfo(Path.Combine(root, RepositoryFiles.SourceFolder));
        if (!source.Exists) return [];

        return source.EnumerateDirectories()
            .Where(folder => RepositoryFiles.EnumerateFiles(folder.FullName, "*.cs").Any())
            .Select(folder => folder.Name)
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>What is wrong with one project's page, or that it has none.</summary>
    private static IEnumerable<string> ProblemsOf(string root, string name)
    {
        string path = $"docs/projects/{name}.md";
        string file = Path.Combine(root, path);
        if (!File.Exists(file))
        {
            yield return $"{RepositoryFiles.SourceFolder}/{name}: no {path}";
            yield break;
        }

        string[] lines = File.ReadAllLines(file);
        if (!NamesAKindOfDoc(lines))
            yield return $"{path}: the opening quote names no kind of doc in bold";

        var kinds = FindProjectKinds(lines);
        if (kinds.Count == 0)
            yield return $"{path}: names no project kind in the first part";
        if (kinds.Count > 1)
            yield return $"{path}: names two project kinds in the first part, {string.Join(" and ", kinds)}";
    }

    /// <summary>Whether the first quote line opens with a kind of doc in bold, as "&gt; **Explanation.**".</summary>
    private static bool NamesAKindOfDoc(string[] lines)
    {
        string? quote = lines.FirstOrDefault(line => line.StartsWith("> ", StringComparison.Ordinal));
        return quote is not null && DocKinds.Any(kind => quote.StartsWith($"> **{kind}.**", StringComparison.Ordinal));
    }

    /// <summary>
    /// The project kinds the page's text names after "is a" or "'s a" before its first "## " heading, each once, in
    /// the order written. The quote, the picture and the title are not text.
    /// </summary>
    private static List<string> FindProjectKinds(string[] lines)
    {
        string first = string.Join(' ', lines
            .TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal))
            .Where(line => line.Length > 0 && line[0] is not ('#' or '>' or '!')));

        return Markers
            .SelectMany(marker => AllIndexes(first, marker).Select(at => (At: at + marker.Length, Marker: marker)))
            .Where(found => found.Marker != "is a " || !IsLetterBefore(first, found.At - found.Marker.Length))
            .OrderBy(found => found.At)
            .Select(found => KindAt(first, found.At))
            .OfType<string>()
            .Distinct()
            .ToList();
    }

    /// <summary>The project kind that starts here, longest first, when a whole word follows it.</summary>
    private static string? KindAt(string text, int at) =>
        ProjectKinds.FirstOrDefault(kind =>
            string.CompareOrdinal(text, at, kind, 0, kind.Length) == 0 &&
            (at + kind.Length == text.Length || !char.IsLetter(text[at + kind.Length])));

    /// <summary>Whether a letter stands just before this place, so "this a" is not read as "is a".</summary>
    private static bool IsLetterBefore(string text, int at) => at > 0 && char.IsLetter(text[at - 1]);

    /// <summary>Every place the marker starts in the text.</summary>
    private static IEnumerable<int> AllIndexes(string text, string marker)
    {
        for (int at = text.IndexOf(marker, StringComparison.Ordinal);
             at >= 0;
             at = text.IndexOf(marker, at + 1, StringComparison.Ordinal))
            yield return at;
    }

    /// <summary>A page's text: its title, a quote naming a kind of doc, then the intro given.</summary>
    private static string Page(string docKind, string intro) =>
        $"# A project\n\n> **{docKind}.** What it does.\n\n![A picture of it](a.svg)\n\n{intro}\n";

    /// <summary>Plants a project with one C# file and, when given, its page.</summary>
    private void PlantProject(string name, string? page)
    {
        Plant($"src/{name}/{name}.csproj", "<Project />");
        Plant($"src/{name}/Thing.cs", "class Thing;");
        if (page is not null) Plant($"docs/projects/{name}.md", page);
    }

    /// <summary>Writes a file at this path, from the planted repository's root.</summary>
    private void Plant(string path, string text)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
