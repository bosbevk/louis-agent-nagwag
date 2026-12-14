using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Nagwag.Rules.Tests.Layout;

/// <summary>
/// Keeps every type in src/ and tests/ from being named with an empty word: no type is, or ends in, Manager, Helper,
/// Utils, Data, Info, Service or Base. A test class is judged by its name without Tests.
/// </summary>
public sealed class TypeNameTests
{
    private static readonly string[] EmptyWords = ["Manager", "Helper", "Utils", "Data", "Info", "Service", "Base"];

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>No type of the repository is named with an empty word.</summary>
    [Test]
    public void EveryType_IsNamedWithNoEmptyWord() => Assert.That(Problems(CSharpFiles.All), Is.Empty);

    /// <summary>An empty word on its own is named.</summary>
    [TestCaseSource(nameof(EmptyWords))]
    public void AnEmptyWordAsTheWholeName_IsNamed(string word)
    {
        Plant($"namespace Nagwag.A;\n\npublic class {word} {{ }}");

        Assert.That(Problems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { $"src/Nagwag.A/X.cs:3: {word} ends in {word}" }));
    }

    /// <summary>An empty word at the end of a name is named.</summary>
    [TestCaseSource(nameof(EmptyWords))]
    public void AnEmptyWordAsTheEnding_IsNamed(string word)
    {
        Plant($"namespace Nagwag.A;\n\npublic class Device{word} {{ }}");

        Assert.That(Problems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { $"src/Nagwag.A/X.cs:3: Device{word} ends in {word}" }));
    }

    /// <summary>Every kind of type counts, a nested one too.</summary>
    [Test]
    public void EveryKindOfType_AndANestedOne_IsNamed()
    {
        Plant("namespace Nagwag.A;\n\npublic record DeviceInfo;\n\npublic struct DeviceData { }\n\n"
              + "public interface IDeviceService { }\n\npublic enum DeviceBase { A }\n\n"
              + "public delegate void DeviceHelper();\n\npublic class Outer { class InnerUtils { } }");

        Assert.That(Problems(CSharpFiles.In(_base)), Has.Count.EqualTo(6));
    }

    /// <summary>A test class is judged by its name without Tests.</summary>
    [Test]
    public void ATestClassForAServiceType_IsNamed()
    {
        Plant("namespace Nagwag.A;\n\npublic class DeviceServiceTests { }");

        Assert.That(Problems(CSharpFiles.In(_base)),
            Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3: DeviceServiceTests ends in Service" }));
    }

    /// <summary>An empty word in the middle, or inside a longer last word, is fine.</summary>
    [TestCase("ServiceArea")]
    [TestCase("Services")]
    [TestCase("Database")]
    [TestCase("DataPoint")]
    [TestCase("Information")]
    [TestCase("Basement")]
    [TestCase("DeviceServiceBuilder")]
    [TestCase("DeviceServiceBuilderTests")]
    public void AnEmptyWordNotTheLastWord_Passes(string name)
    {
        Plant($"namespace Nagwag.A;\n\npublic class {name} {{ }}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>Writes the planted tree's one file.</summary>
    private void Plant(string code)
    {
        string full = Path.Combine(_base, "src/Nagwag.A/X.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, code);
    }

    /// <summary>One line for each type named with an empty word.</summary>
    private static List<string> Problems(IEnumerable<CSharpFiles.CSharpFile> files) =>
        files.SelectMany(file => file.Root.DescendantNodes().Select(NameOf)
                .Where(name => name != default && EmptyWords.Contains(LastWord(name.Text)))
                .Select(name => $"{file.Path}:{name.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: "
                                + $"{name.Text} ends in {LastWord(name.Text)}"))
            .ToList();

    /// <summary>The name of a type or delegate declaration, and nothing for any other node.</summary>
    private static SyntaxToken NameOf(SyntaxNode node) => node switch
    {
        BaseTypeDeclarationSyntax type => type.Identifier,
        DelegateDeclarationSyntax declared => declared.Identifier,
        _ => default
    };

    /// <summary>The last PascalCase word of a name, judging a test class without its Tests ending.</summary>
    private static string LastWord(string name)
    {
        string judged = name.Length > "Tests".Length && name.EndsWith("Tests", StringComparison.Ordinal)
            ? name[..^"Tests".Length]
            : name;
        int start = judged.ToCharArray().Select((letter, index) => (letter, index))
            .Where(each => char.IsUpper(each.letter)).Select(each => each.index).DefaultIfEmpty(0).Max();
        return judged[start..];
    }
}
