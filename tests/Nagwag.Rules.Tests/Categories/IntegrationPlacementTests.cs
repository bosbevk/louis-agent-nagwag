using System.Text.RegularExpressions;

namespace Nagwag.Rules.Tests.Categories;

/// <summary>
/// Keeps unit and integration tests apart: a test class carries [Category("Integration")] exactly when its project is
/// an .IntegrationTests one, and a test class that starts a process carries it too, so the unit run never starts one.
/// </summary>
public sealed partial class IntegrationPlacementTests
{
    /// <summary>The mark an integration test class carries, as it is written in the source.</summary>
    private const string Mark = "Category(\"Integration\")";

    /// <summary>The ending an attribute's class name has and its use may leave off.</summary>
    private const string AttributeEnding = "Attribute";

    /// <summary>The attributes that make a method a test, NUnit's and a theory.</summary>
    private static readonly HashSet<string> TestAttributes = ["Test", "TestCase", "TestCaseSource", "Theory"];

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase()
    {
        if (Directory.Exists(_base)) Directory.Delete(_base, recursive: true);
    }

    /// <summary>Every test class in the repository is marked exactly when its project is an integration one.</summary>
    [Test]
    public void EveryTestClass_IsMarkedExactlyWhenItsProjectIsAnIntegrationOne()
    {
        var misplaced = FindMisplaced(RepositoryFiles.FindRoot());

        Assert.That(misplaced, Is.Empty);
    }

    /// <summary>Every test class in the repository that starts a process is marked Integration.</summary>
    [Test]
    public void EveryTestClassStartingAProcess_IsMarked()
    {
        var unmarked = FindUnmarkedProcessStarters(RepositoryFiles.FindRoot());

        Assert.That(unmarked, Is.Empty);
    }

    /// <summary>The scan reads many real test classes, the integration one too, so it can't pass on nothing.</summary>
    [Test]
    public void TheScan_ReadsTheRealTestClasses()
    {
        var testClasses = ReadTestClasses(RepositoryFiles.FindRoot());

        Assert.Multiple(() =>
        {
            Assert.That(testClasses, Has.Count.GreaterThan(150));
            Assert.That(testClasses.Where(found => found.Marked).Select(found => found.Name),
                Does.Contain("ProcessExitTests"));
        });
    }

    /// <summary>An unmarked test class in an integration project is named; a marked one beside it isn't.</summary>
    [Test]
    public void AnUnmarkedClassInAnIntegrationProject_IsNamed()
    {
        Plant("A.IntegrationTests/Bare.cs", TestClass("", "Bare"));
        Plant("A.IntegrationTests/Marked.cs", TestClass("[Category(\"Integration\")]", "Marked"));

        var misplaced = FindMisplaced(_base);

        Assert.That(misplaced,
            Is.EqualTo(new[] { "tests/A.IntegrationTests/Bare.cs: Bare is in an integration project, unmarked" }));
    }

    /// <summary>A marked test class in a unit project is named; an unmarked one, and a marked helper, aren't.</summary>
    [Test]
    public void AMarkedClassInAUnitProject_IsNamed()
    {
        Plant("A.Tests/Marked.cs", TestClass("[Category(\"Integration\")]", "Marked"));
        Plant("A.Tests/Bare.cs", TestClass("", "Bare"));
        Plant("A.Tests/Helper.cs", "[Category(\"Integration\")]\npublic static class Helper { }");

        var misplaced = FindMisplaced(_base);

        Assert.That(misplaced,
            Is.EqualTo(new[] { "tests/A.Tests/Marked.cs: Marked is marked Integration, in a unit project" }));
    }

    /// <summary>
    /// The mark counts wherever it sits in the run of attributes above the class, in a bracket of several or on a
    /// line of its own, and a [TestCase] among other attributes makes a test class.
    /// </summary>
    [Test]
    public void TheMarkAnywhereInTheRunOfAttributes_Counts()
    {
        Plant("A.IntegrationTests/Joined.cs", TestClass("[Category(\"Integration\"), NonParallelizable]", "Joined"));
        Plant("A.IntegrationTests/Lines.cs", TestClass("[NonParallelizable]\n[Category(\"Integration\")]\n[Order(1)]",
            "Lines"));
        Plant("A.Tests/Joined.cs", TestClass("[NonParallelizable, Category(\"Integration\")]", "Joined"));
        Plant("A.Tests/Cased.cs",
            "[Category(\"Integration\")]\npublic class Cased\n{\n    [Order(1), TestCase(2)] void Runs(int a) { }\n}");

        var misplaced = FindMisplaced(_base);

        Assert.That(misplaced,
            Is.EqualTo(new[]
            {
                "tests/A.Tests/Cased.cs: Cased is marked Integration, in a unit project",
                "tests/A.Tests/Joined.cs: Joined is marked Integration, in a unit project"
            }));
    }

    /// <summary>
    /// An unmarked unit test class that calls Process.Start, makes a ProcessStartInfo or a new Process is named; a
    /// marked one, and one with no test, aren't.
    /// </summary>
    [Test]
    public void AnUnmarkedClassStartingAProcess_IsNamed()
    {
        Plant("A.Tests/Starts.cs", TestClass("", "Starts", "Process.Start(\"git\");"));
        Plant("A.Tests/Info.cs", TestClass("", "Info", "var info = new ProcessStartInfo(\"git\");"));
        Plant("A.Tests/Made.cs", TestClass("", "Made", "using var child = new Process();"));
        Plant("A.IntegrationTests/Marked.cs",
            TestClass("[Category(\"Integration\")]", "Marked", "Process.Start(\"git\");"));
        Plant("A.Tests/Helper.cs",
            "public static class Helper\n{\n    public static void Go() => Process.Start(\"git\");\n}");

        var unmarked = FindUnmarkedProcessStarters(_base);

        Assert.That(unmarked,
            Is.EqualTo(new[]
            {
                "tests/A.Tests/Info.cs: Info starts a process, unmarked",
                "tests/A.Tests/Made.cs: Made starts a process, unmarked",
                "tests/A.Tests/Starts.cs: Starts starts a process, unmarked"
            }));
    }

    /// <summary>A process named only in a comment or a string is no use; a real call beside it is named.</summary>
    [Test]
    public void AProcessNamedOnlyInACommentOrAString_IsNoUse()
    {
        Plant("A.Tests/Said.cs", TestClass("", "Said",
            "// Process.Start(\"git\") leaves the process.\n var text = \"new Process() and ProcessStartInfo\";"));
        Plant("A.Tests/Quoted.cs", TestClass("", "Quoted", "var text = $\"\"\"{Name(\"Process.Start(\")}\"\"\";"));
        Plant("A.Tests/Called.cs", TestClass("", "Called", "/* a note */ Process.Start(\"git\");"));

        var unmarked = FindUnmarkedProcessStarters(_base);

        Assert.That(unmarked, Is.EqualTo(new[] { "tests/A.Tests/Called.cs: Called starts a process, unmarked" }));
    }

    /// <summary>Each test class whose mark and project disagree, as "file: class and why".</summary>
    private static List<string> FindMisplaced(string root) =>
        ReadTestClasses(root).Where(found => found.Marked != found.InIntegrationProject)
            .Select(found => found.Marked
                ? $"{found.File}: {found.Name} is marked Integration, in a unit project"
                : $"{found.File}: {found.Name} is in an integration project, unmarked")
            .Order(StringComparer.Ordinal).ToList();

    /// <summary>Each unmarked test class that starts a process, as "file: class and why".</summary>
    private static List<string> FindUnmarkedProcessStarters(string root) =>
        ReadTestClasses(root).Where(found => found.StartsAProcess && !found.Marked)
            .Select(found => $"{found.File}: {found.Name} starts a process, unmarked")
            .Order(StringComparer.Ordinal).ToList();

    /// <summary>The classes holding a test in every C# file under tests/, each with its mark and its uses.</summary>
    private static List<SourceClass> ReadTestClasses(string root) =>
        RepositoryFiles.EnumerateFiles(Path.Combine(root, "tests"), "*.cs")
            .SelectMany(path => ReadTestClasses(Relative(root, path), File.ReadAllText(path)))
            .ToList();

    /// <summary>
    /// The classes in one file that hold a test of their own, not only in a class nested in them. The structure is
    /// read from the code with its comments and literals blanked, and the mark from the source at the same places.
    /// </summary>
    private static IEnumerable<SourceClass> ReadTestClasses(string file, string source)
    {
        string code = CodeWithoutLiterals.Blank(source);
        var sections = FindAttributeSections(code);
        var classes = ClassDeclaration().Matches(code)
            .Select(found => new Declaration(found.Groups["name"].Value, found.Index,
                FindBody(code, found.Index + found.Length)))
            .ToList();

        foreach (var declared in classes)
        {
            bool holdsATest = sections.Any(section =>
                NamesIn(code, section).Any(TestAttributes.Contains) &&
                FindOwner(classes, section.Start.Value) == declared);
            if (!holdsATest) continue;

            bool marked = FindRunAbove(code, sections, declared.Keyword)
                .Any(section => source[section].Contains(Mark, StringComparison.Ordinal));
            bool startsAProcess = ProcessUse().IsMatch(code[declared.Body]);
            yield return new SourceClass(file, declared.Name, marked, startsAProcess);
        }
    }

    /// <summary>
    /// Every attribute section in the code, from its opening bracket to its closing one: a bracket at the start of
    /// a member or a statement, where an index or a collection never stands.
    /// </summary>
    private static List<Range> FindAttributeSections(string code)
    {
        List<Range> sections = [];
        for (int at = 0; at < code.Length; at++)
        {
            if (code[at] != '[') continue;

            int before = at - 1;
            while (before >= 0 && char.IsWhiteSpace(code[before])) before--;
            if (before >= 0 && code[before] is not ('{' or '}' or ';' or ']')) continue;

            sections.Add(new Range(at, FindClosing(code, at, '[', ']') + 1));
        }

        return sections;
    }

    /// <summary>The run of attribute sections right above a declaration, over its modifiers.</summary>
    private static List<Range> FindRunAbove(string code, List<Range> sections, int keyword)
    {
        List<Range> run = [];
        int at = keyword - 1;
        while (at >= 0 && (char.IsWhiteSpace(code[at]) || char.IsLetter(code[at]))) at--;

        while (at >= 0 && code[at] == ']')
        {
            int index = sections.FindIndex(section => section.End.Value == at + 1);
            if (index < 0) break;

            run.Add(sections[index]);
            at = sections[index].Start.Value - 1;
            while (at >= 0 && char.IsWhiteSpace(code[at])) at--;
        }

        return run;
    }

    /// <summary>The names of the attributes in one section, with no target, namespace or Attribute ending.</summary>
    private static IEnumerable<string> NamesIn(string code, Range section)
    {
        string inside = code[(section.Start.Value + 1)..(section.End.Value - 1)];
        List<string> names = [];
        int depth = 0, start = 0;
        for (int at = 0; at <= inside.Length; at++)
        {
            char character = at < inside.Length ? inside[at] : ',';
            depth += character switch { '(' or '[' => 1, ')' or ']' => -1, _ => 0 };
            if (character != ',' || depth != 0) continue;

            names.Add(NameOf(inside[start..at]));
            start = at + 1;
        }

        return names;
    }

    /// <summary>One attribute's short name: "method: NUnit.Framework.TestAttribute(1)" is "Test".</summary>
    private static string NameOf(string attribute)
    {
        string name = attribute.Split('(')[0].Split(':', '.')[^1].Trim();

        return name.EndsWith(AttributeEnding, StringComparison.Ordinal) ? name[..^AttributeEnding.Length] : name;
    }

    /// <summary>The body of a class, between its braces, or nothing for a class declared with no body.</summary>
    private static Range FindBody(string code, int afterName)
    {
        int open = code.IndexOfAny(['{', ';'], afterName);
        if (open < 0 || code[open] == ';') return new Range(afterName, afterName);

        return new Range(open, FindClosing(code, open, '{', '}') + 1);
    }

    /// <summary>The innermost class whose body holds this place.</summary>
    private static Declaration? FindOwner(List<Declaration> classes, int at) =>
        classes.Where(declared => declared.Body.Start.Value < at && at < declared.Body.End.Value)
            .MaxBy(declared => declared.Body.Start.Value);

    /// <summary>Where the bracket opened here closes, counting the brackets nested in it.</summary>
    private static int FindClosing(string code, int open, char opening, char closing)
    {
        int depth = 0;
        for (int at = open; at < code.Length; at++)
        {
            char character = code[at];
            depth += character == opening ? 1 : 0;
            depth -= character == closing ? 1 : 0;
            if (depth == 0) return at;
        }

        return code.Length - 1;
    }

    /// <summary>A path from the root, with forward slashes.</summary>
    private static string Relative(string root, string path) => Path.GetRelativePath(root, path).Replace('\\', '/');

    /// <summary>Writes a C# file, and its folder, into the planted tree under tests/.</summary>
    private void Plant(string relativePath, string content)
    {
        string path = Path.Combine(_base, "tests", relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    /// <summary>A test class with the given attribute lines above it and the given line in its one test.</summary>
    private static string TestClass(string attributes, string name, string body = "") =>
        $$"""
          {{attributes}}
          public class {{name}}
          {
              [Test]
              public void Runs()
              {
                  {{body}}
              }
          }
          """;

    /// <summary>A test class found under tests/, with whether it is marked and whether it starts a process.</summary>
    private sealed record SourceClass(string File, string Name, bool Marked, bool StartsAProcess)
    {
        /// <summary>Whether the class sits in an .IntegrationTests project, the first folder under tests/.</summary>
        public bool InIntegrationProject =>
            File.Split('/')[1].EndsWith(".IntegrationTests", StringComparison.Ordinal);
    }

    /// <summary>A class declared in the code: its name, where its keyword stands, and its body.</summary>
    private sealed record Declaration(string Name, int Keyword, Range Body);

    /// <summary>
    /// A class's keyword and name, never a constraint's "class": it finds "public sealed class Joined", and not
    /// "where T : class, new()".
    /// </summary>
    [GeneratedRegex(@"(?<![:,]\s*)\bclass\s+(?<name>\w+)")]
    private static partial Regex ClassDeclaration();

    /// <summary>
    /// A call that starts a process, a whole name each time: it finds "Process.Start(info)" and
    /// "new ProcessStartInfo()", and not "process.StartInfo" or "myProcess.Start()".
    /// </summary>
    [GeneratedRegex(@"\bProcess\.Start\b|\bProcessStartInfo\b|\bnew\s+Process\b")]
    private static partial Regex ProcessUse();
}
