using System.Text.RegularExpressions;

namespace Nagwag.Rules.Tests.Categories;

/// <summary>
/// Keeps unit and integration tests apart, since the unit run leaves out the Integration category and only the
/// integration projects run it. It reads every attribute's category from the code: Category by any spelling of its
/// name, an attribute named Integration, and a Category = argument. A value that isn't one plain literal is named as
/// unreadable in any project. In a unit project, an Integration category anywhere, and any SetCategory call, is
/// named. In an integration project, and wherever a test class starts a process, the class's own attributes must
/// carry the mark.
/// </summary>
public sealed partial class IntegrationPlacementTests
{
    /// <summary>The category that keeps a test out of the unit run, and an attribute's name that sets it.</summary>
    private const string Integration = "Integration";

    /// <summary>The short name of the attribute that sets a category, and of the argument that does.</summary>
    private const string CategoryName = "Category";

    /// <summary>Where a category stands when it sits in no class.</summary>
    private const string Assembly = "assembly";

    /// <summary>A test case's call that gives it a category while the tests are being built.</summary>
    private const string SetCategoryCall = ".SetCategory";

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
        var testClasses = ReadFiles(RepositoryFiles.FindRoot()).SelectMany(ReadTestClasses).ToList();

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

    /// <summary>
    /// A marked test class in a unit project is named, and a marked helper holding no test too, since its category
    /// would reach any test that comes to sit in it or derive from it; an unmarked class isn't.
    /// </summary>
    [Test]
    public void AMarkedClassInAUnitProject_IsNamed()
    {
        Plant("A.Tests/Marked.cs", TestClass("[Category(\"Integration\")]", "Marked"));
        Plant("A.Tests/Bare.cs", TestClass("", "Bare"));
        Plant("A.Tests/Helper.cs", "[Category(\"Integration\")]\npublic static class Helper { }");

        var misplaced = FindMisplaced(_base);

        Assert.That(misplaced,
            Is.EqualTo(new[]
            {
                "tests/A.Tests/Helper.cs: Helper is marked Integration, in a unit project",
                "tests/A.Tests/Marked.cs: Marked is marked Integration, in a unit project"
            }));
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

    /// <summary>The mark with spaces around its value is still the mark, in a unit project named.</summary>
    [Test]
    public void ASpacedMarkInAUnitProject_IsNamed()
    {
        Plant("A.Tests/Spaced.cs", TestClass("[Category( \"Integration\" )]", "Spaced"));

        var misplaced = FindMisplaced(_base);

        Assert.That(misplaced,
            Is.EqualTo(new[] { "tests/A.Tests/Spaced.cs: Spaced is marked Integration, in a unit project" }));
    }

    /// <summary>
    /// The mark is read by any spelling of its attribute's name, with its namespace or its Attribute ending, and an
    /// attribute named Integration is the mark too; in an integration project such a mark counts.
    /// </summary>
    [Test]
    public void TheMarkByAnySpellingOfItsName_IsRead()
    {
        Plant("A.Tests/Long.cs", TestClass("[CategoryAttribute(\"Integration\")]", "Long"));
        Plant("A.Tests/Full.cs", TestClass("[NUnit.Framework.Category(\"Integration\")]", "Full"));
        Plant("A.Tests/Own.cs", TestClass("[Integration]", "Own"));
        Plant("A.IntegrationTests/Global.cs",
            TestClass("[global::NUnit.Framework.CategoryAttribute(\"Integration\")]", "Global"));

        var misplaced = FindMisplaced(_base);

        Assert.That(misplaced,
            Is.EqualTo(new[]
            {
                "tests/A.Tests/Full.cs: Full is marked Integration, in a unit project",
                "tests/A.Tests/Long.cs: Long is marked Integration, in a unit project",
                "tests/A.Tests/Own.cs: Own is marked Integration, in a unit project"
            }));
    }

    /// <summary>The mark on a test method of an unmarked class in a unit project is named, with its class.</summary>
    [Test]
    public void AMarkOnAMethodInAUnitProject_IsNamed()
    {
        Plant("A.Tests/OnMethod.cs",
            "public class OnMethod\n{\n    [Test, Category(\"Integration\")]\n    public void Runs() { }\n}");

        var misplaced = FindMisplaced(_base);

        Assert.That(misplaced,
            Is.EqualTo(new[] { "tests/A.Tests/OnMethod.cs: OnMethod is marked Integration, in a unit project" }));
    }

    /// <summary>A mark in a comment is no mark: not named in a unit project, unmarked in an integration one.</summary>
    [Test]
    public void AMarkInAComment_IsNoMark()
    {
        Plant("A.Tests/Noted.cs", TestClass("[NonParallelizable /* Category(\"Integration\") */]", "Noted"));
        Plant("A.IntegrationTests/Noted.cs", TestClass("[NonParallelizable /* Category(\"Integration\") */]", "Noted"));

        var misplaced = FindMisplaced(_base);

        Assert.That(misplaced,
            Is.EqualTo(new[] { "tests/A.IntegrationTests/Noted.cs: Noted is in an integration project, unmarked" }));
    }

    /// <summary>
    /// The value is read from a verbatim or raw literal and trimmed, and a Category argument of any attribute is
    /// read part by part, each named in a unit project.
    /// </summary>
    [Test]
    public void EveryPlainWayToWriteTheValue_IsRead()
    {
        Plant("A.Tests/Verbatim.cs", TestClass("[Category(@\"Integration\")]", "Verbatim"));
        Plant("A.Tests/Raw.cs", TestClass("[Category(\"\"\"Integration\"\"\")]", "Raw"));
        Plant("A.Tests/Padded.cs", TestClass("[Category(\"Integration \")]", "Padded"));
        Plant("A.Tests/Cased.cs",
            "class Cased { [TestCase(1, Category = \"Unit, Integration\")] void Runs(int a) { } }");
        Plant("A.Tests/Fixture.cs", TestClass("[TestFixture(Category = \"Integration\")]", "Fixture"));

        var misplaced = FindMisplaced(_base);

        Assert.That(misplaced,
            Is.EqualTo(new[]
            {
                "tests/A.Tests/Cased.cs: Cased is marked Integration, in a unit project",
                "tests/A.Tests/Fixture.cs: Fixture is marked Integration, in a unit project",
                "tests/A.Tests/Padded.cs: Padded is marked Integration, in a unit project",
                "tests/A.Tests/Raw.cs: Raw is marked Integration, in a unit project",
                "tests/A.Tests/Verbatim.cs: Verbatim is marked Integration, in a unit project"
            }));
    }

    /// <summary>
    /// A marked class holding no test of its own is named in a unit project, since NUnit gives its category to the
    /// test classes nested in it and derived from it.
    /// </summary>
    [Test]
    public void AMarkedClassHoldingNoTest_IsNamed()
    {
        Plant("A.Tests/Outer.cs", "[Category(\"Integration\")] class Outer { class Inner { [Test] void Runs() { } } }");
        Plant("A.Tests/Base.cs",
            "[Category(\"Integration\")] abstract class Base { } class Derived : Base { [Test] void Runs() { } }");

        var misplaced = FindMisplaced(_base);

        Assert.That(misplaced,
            Is.EqualTo(new[]
            {
                "tests/A.Tests/Base.cs: Base is marked Integration, in a unit project",
                "tests/A.Tests/Outer.cs: Outer is marked Integration, in a unit project"
            }));
    }

    /// <summary>
    /// A category whose value is no plain literal is named as unreadable in any project, and never guessed: in an
    /// integration project its class is unmarked too.
    /// </summary>
    [Test]
    public void AnUnreadableCategory_IsNamedInAnyProject()
    {
        Plant("A.Tests/Named.cs", TestClass("[Category(Names.Integration)]", "Named"));
        Plant("A.Tests/Joined.cs", TestClass("[Category(\"Integ\" + \"ration\")]", "Joined"));
        Plant("A.Tests/Argued.cs", TestClass("[Category(name: \"Integration\")]", "Argued"));
        Plant("A.Tests/Filled.cs", TestClass("[Category($\"Integration\")]", "Filled"));
        Plant("A.Tests/Noted.cs", TestClass("[Category(/* why */ \"Integration\")]", "Noted"));
        Plant("A.Tests/Cased.cs", TestClass("[TestFixture(Category = Names.Integration)]", "Cased"));
        Plant("A.IntegrationTests/Named.cs", TestClass("[Category(Names.Integration)]", "Named"));

        var misplaced = FindMisplaced(_base);

        Assert.That(misplaced,
            Is.EqualTo(new[]
            {
                "tests/A.IntegrationTests/Named.cs: Named has an unreadable category",
                "tests/A.IntegrationTests/Named.cs: Named is in an integration project, unmarked",
                "tests/A.Tests/Argued.cs: Argued has an unreadable category",
                "tests/A.Tests/Cased.cs: Cased has an unreadable category",
                "tests/A.Tests/Filled.cs: Filled has an unreadable category",
                "tests/A.Tests/Joined.cs: Joined has an unreadable category",
                "tests/A.Tests/Named.cs: Named has an unreadable category",
                "tests/A.Tests/Noted.cs: Noted has an unreadable category"
            }));
    }

    /// <summary>
    /// An Integration category for the whole assembly, and a test case's SetCategory call, are named in a unit
    /// project; the call isn't in an integration one.
    /// </summary>
    [Test]
    public void TheAssemblysCategoryAndASetCategoryCall_AreNamedInAUnitProject()
    {
        Plant("A.Tests/Assembly.cs", "using NUnit.Framework;\n[assembly: Category(\"Integration\")]");
        string cases = "class Cases { object[] All = [new TestCaseData(1).SetCategory(\"Unit\")]; }";
        Plant("A.Tests/Cases.cs", cases);
        Plant("A.IntegrationTests/Cases.cs", cases);

        var misplaced = FindMisplaced(_base);

        Assert.That(misplaced,
            Is.EqualTo(new[]
            {
                "tests/A.Tests/Assembly.cs: assembly is marked Integration, in a unit project",
                "tests/A.Tests/Cases.cs: Cases calls SetCategory, in a unit project"
            }));
    }

    /// <summary>A category other than Integration, in another case too, is no mark and isn't named.</summary>
    [Test]
    public void AnotherCategory_IsNotNamed()
    {
        Plant("A.Tests/Lower.cs", TestClass("[Category(\"integration\")]", "Lower"));
        Plant("A.Tests/Unit.cs", TestClass("[Category(\"Unit\")]", "Unit"));

        var misplaced = FindMisplaced(_base);

        Assert.That(misplaced, Is.Empty);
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

    /// <summary>
    /// Each category under tests/ that is wrong for its project or can't be read, as "file: class and why".
    /// </summary>
    private static List<string> FindMisplaced(string root) =>
        ReadFiles(root).SelectMany(FindMisplaced).Order(StringComparer.Ordinal).ToList();

    /// <summary>Each unmarked test class that starts a process, as "file: class and why".</summary>
    private static List<string> FindUnmarkedProcessStarters(string root) =>
        ReadFiles(root).SelectMany(ReadTestClasses).Where(found => found.StartsAProcess && !found.Marked)
            .Select(found => $"{found.File}: {found.Name} starts a process, unmarked")
            .Order(StringComparer.Ordinal).ToList();

    /// <summary>Every C# file under tests/, read.</summary>
    private static List<SourceFile> ReadFiles(string root) =>
        RepositoryFiles.EnumerateFiles(Path.Combine(root, "tests"), "*.cs")
            .Select(path => SourceFile.Of(Relative(root, path), File.ReadAllText(path)))
            .ToList();

    /// <summary>What one file's categories get wrong for its project, each with the class it belongs to.</summary>
    private static IEnumerable<string> FindMisplaced(SourceFile file)
    {
        foreach (var section in file.Sections)
        {
            var readings = ReadSection(file, section).ToList();
            string owner = file.OwnerOf(section.Start.Value);
            if (readings.Contains(CategoryReading.Unreadable))
                yield return $"{file.RelativePath}: {owner} has an unreadable category";
            if (readings.Contains(CategoryReading.Integration) && !file.InIntegrationProject)
                yield return $"{file.RelativePath}: {owner} is marked Integration, in a unit project";
        }

        var unmarked = ReadTestClasses(file).Where(found => !found.Marked)
            .Select(found => $"{found.File}: {found.Name} is in an integration project, unmarked");
        var setters = FindSetCategoryCalls(file)
            .Select(owner => $"{file.RelativePath}: {owner} calls SetCategory, in a unit project");
        foreach (string found in file.InIntegrationProject ? unmarked : setters) yield return found;
    }

    /// <summary>
    /// The classes in one file that hold a test of their own, not only in a class nested in them, each with whether
    /// its own attributes carry the mark and whether it starts a process.
    /// </summary>
    private static IEnumerable<SourceClass> ReadTestClasses(SourceFile file)
    {
        foreach (var declared in file.Classes)
        {
            bool holdsATest = file.Sections.Any(section =>
                AttributeSections.NamesATest(file.Code, section) &&
                declared.Body.Equals(file.FindOwningBody(section.Start.Value)));
            if (!holdsATest) continue;

            bool marked = declared.Run.Any(section => ReadSection(file, section).Contains(CategoryReading.Integration));
            bool startsAProcess = ProcessUse().IsMatch(file.Code[declared.Body]);
            yield return new SourceClass(file.RelativePath, declared.Name, marked, startsAProcess);
        }
    }

    /// <summary>What each attribute in one section says of the category.</summary>
    private static IEnumerable<CategoryReading> ReadSection(SourceFile file, Range section) =>
        AttributeSections.FindParts(file.Code, section).SelectMany(attribute => ReadAttribute(file, attribute));

    /// <summary>
    /// What one attribute says of the category: an attribute named Integration is the mark, Category's one value is
    /// read, and any other attribute is read by its Category = arguments.
    /// </summary>
    private static IEnumerable<CategoryReading> ReadAttribute(SourceFile file, Range attribute)
    {
        string name = AttributeSections.NameOf(file.Code[attribute]);
        int open = file.Code.IndexOf('(', attribute.Start.Value, attribute.End.Value - attribute.Start.Value);
        if (name == Integration) return [CategoryReading.Integration];
        if (open < 0) return name == CategoryName ? [CategoryReading.Unreadable] : [];

        int close = AttributeSections.FindClosing(file.Code, open, '(', ')');
        if (name == CategoryName) return [ReadValue(file, new Range(open + 1, close), listed: false)];

        return AttributeSections.FindParts(file.Code, new Range(open, close + 1))
            .Select(argument => FindNamedCategory(file.Code, argument)).OfType<Range>()
            .Select(value => ReadValue(file, value, listed: true));
    }

    /// <summary>Where the value of a "Category = ..." argument stands, or nothing for another argument.</summary>
    private static Range? FindNamedCategory(string code, Range argument)
    {
        string written = code[argument].TrimStart();
        if (!written.StartsWith(CategoryName, StringComparison.Ordinal)) return null;

        string rest = written[CategoryName.Length..].TrimStart();
        if (!rest.StartsWith('=') || rest.StartsWith("==", StringComparison.Ordinal)) return null;

        return new Range(code.IndexOf('=', argument.Start.Value) + 1, argument.End);
    }

    /// <summary>
    /// Whether a value names Integration, trimmed as NUnit trims it and, as a list, split at its commas. Anything but
    /// one plain literal in its place is unreadable.
    /// </summary>
    private static CategoryReading ReadValue(SourceFile file, Range value, bool listed)
    {
        string? literal = ReadLiteral(file.Code[value], file.Source[value]);
        if (literal is null) return CategoryReading.Unreadable;

        string[] names = listed ? literal.Split(',') : [literal];

        return names.Any(name => name.Trim() == Integration) ? CategoryReading.Integration : CategoryReading.None;
    }

    /// <summary>
    /// The text of the one plain literal that stands here: "..." with no escape, @"..." or a raw """...""". Code, a
    /// comment, an interpolation or two literals in its place give nothing.
    /// </summary>
    private static string? ReadLiteral(string code, string source)
    {
        if (!string.IsNullOrWhiteSpace(code)) return null;

        string text = source.Trim();
        int quotes = text.TakeWhile(character => character == '"').Count();
        string fence = quotes >= 3 ? new string('"', quotes) : "\"";

        return text switch
        {
            ['@', ..] => Unquoted(text[1..], fence, inside => !inside.Contains('"')),
            _ when quotes >= 3 => Unquoted(text, fence, inside => !inside.Contains(fence, StringComparison.Ordinal)),
            _ => Unquoted(text, fence, inside => inside.IndexOfAny(['"', '\\']) < 0)
        };
    }

    /// <summary>What stands between the fences, when the text opens and closes with them and it's plain.</summary>
    private static string? Unquoted(string text, string fence, Func<string, bool> plain)
    {
        bool fenced = text.Length >= 2 * fence.Length && text.StartsWith(fence, StringComparison.Ordinal) &&
                      text.EndsWith(fence, StringComparison.Ordinal);
        if (!fenced) return null;

        string inside = text[fence.Length..^fence.Length];

        return plain(inside) ? inside : null;
    }

    /// <summary>The class each SetCategory call sits in.</summary>
    private static IEnumerable<string> FindSetCategoryCalls(SourceFile file)
    {
        string code = file.Code;
        int at = -1;
        while ((at = code.IndexOf(SetCategoryCall, at + 1, StringComparison.Ordinal)) >= 0)
        {
            int after = at + SetCategoryCall.Length;
            while (after < code.Length && char.IsWhiteSpace(code[after])) after++;
            if (after < code.Length && code[after] == '(') yield return file.OwnerOf(at);
        }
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

    /// <summary>What an attribute says of the Integration category.</summary>
    private enum CategoryReading
    {
        None,
        Integration,
        Unreadable
    }

    /// <summary>A test class found under tests/, with whether it is marked and whether it starts a process.</summary>
    private sealed record SourceClass(string File, string Name, bool Marked, bool StartsAProcess);

    /// <summary>A class declared in the code: its name, its body, and the run of attribute sections above it.</summary>
    private sealed record Declaration(string Name, Range Body, List<Range> Run);

    /// <summary>
    /// A C# file under tests/, read once: its source, its code with comments and literals blanked, its attribute
    /// sections and its classes, all found in the code so a comment or a string holds none.
    /// </summary>
    private sealed record SourceFile(
        string RelativePath,
        string Source,
        string Code,
        List<Range> Sections,
        List<Declaration> Classes)
    {
        /// <summary>Reads one file's attribute sections and classes from its blanked code.</summary>
        public static SourceFile Of(string relativePath, string source)
        {
            string code = CodeWithoutLiterals.Blank(source);
            var sections = AttributeSections.Find(code);
            var classes = ClassDeclaration().Matches(code)
                .Select(found => new Declaration(found.Groups["name"].Value,
                    AttributeSections.FindBody(code, found.Index + found.Length),
                    AttributeSections.FindRunAbove(code, sections, found.Index)))
                .ToList();

            return new SourceFile(relativePath, source, code, sections, classes);
        }

        /// <summary>Whether the file sits in an .IntegrationTests project, the first folder under tests/.</summary>
        public bool InIntegrationProject =>
            RelativePath.Split('/')[1].EndsWith(".IntegrationTests", StringComparison.Ordinal);

        /// <summary>The innermost class body around this place.</summary>
        public Range? FindOwningBody(int at) =>
            AttributeSections.FindOwner(Classes.Select(declared => declared.Body), at);

        /// <summary>The class a place belongs to: the one it's above, else the one it's in, else assembly.</summary>
        public string OwnerOf(int at)
        {
            var body = FindOwningBody(at);
            var owner = Classes.FirstOrDefault(declared => declared.Run.Any(section => section.Start.Value == at)) ??
                        Classes.FirstOrDefault(declared => declared.Body.Equals(body));

            return owner?.Name ?? Assembly;
        }
    }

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
