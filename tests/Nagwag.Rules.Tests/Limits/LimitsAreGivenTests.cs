using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Nagwag.Rules.Tests.Layout;

namespace Nagwag.Rules.Tests.Limits;

/// <summary>
/// Keeps a part that holds to a limit on the limits object it was given, read where it is needed: no part in src/
/// makes its own, lets it be left out, or copies a limit out. Only a limits type holds defaults, and a test builds
/// the limits it means.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed class LimitsAreGivenTests
{
    private const string Hint = """
                                a part that keeps to a limit takes the limits object as a required parameter and
                                reads it where it needs it: no `XLimits? limits = null`, no `?? new XLimits()`, no
                                `new XLimits().Value`, no limits object of its own, no limit copied into a field
                                (.claude/rules/csharp.md, Values)
                                """;

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>No part in src/ makes, defaults, leaves out or copies out its limits.</summary>
    [Test]
    public void NoPart_MakesOrDefaultsItsOwnLimits() => Assert.That(Problems(CSharpFiles.All), Is.Empty, Hint);

    /// <summary>
    /// The presence driver's own limits are read in one place, by the settings that start from them, so nothing goes
    /// round the start's check of those settings. The scan must find that file, so it can't pass by reading nothing.
    /// </summary>
    [Test]
    public void ThePresenceDriversOwnLimits_AreReadInOnePlace()
    {
        var readers = CSharpFiles.All
            .Where(file => file.Path.StartsWith($"{RepositoryFiles.SourceFolder}/", StringComparison.Ordinal))
            .Where(file => file.Root.DescendantNodes().OfType<MemberAccessExpressionSyntax>()
                .Any(read => read.ToString().EndsWith("PresenceLimits.Provisional", StringComparison.Ordinal)))
            .Select(file => file.Path);

        Assert.That(readers,
            Is.EqualTo(new[] { "src/Nagwag.Devices.Service/Presence/Driver/PresenceSensorsOptions.cs" }));
    }

    /// <summary>A part's property that makes its own limits object is named.</summary>
    [Test]
    public void ALimitsObjectMadeByName_IsNamed()
    {
        Plant("class Part\n{\n    HostLimits Limits { get; } = new HostLimits(3);\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3" }));
    }

    /// <summary>A bare new() given to a part's limits property is named.</summary>
    [Test]
    public void ALimitsObjectMadeByABareNew_IsNamed()
    {
        Plant("class Part\n{\n    public static HostLimits Own { get; } = new(\n        engines: 3);\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3" }));
    }

    /// <summary>A bare new() given to a part's limits field is named.</summary>
    [Test]
    public void ALimitsFieldMadeByABareNew_IsNamed()
    {
        Plant("class Part\n{\n    private readonly HostLimits _host = new();\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3" }));
    }

    /// <summary>A limits object made when the one given is missing is named.</summary>
    [Test]
    public void ALimitsObjectMadeWhenMissing_IsNamed()
    {
        Plant("class Part(HostLimits limits)\n{\n    int Most => (limits ?? new HostLimits()).Engines;\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3" }));
    }

    /// <summary>A limit read from a limits object made on the spot is named.</summary>
    [Test]
    public void ALimitReadFromAFreshObject_IsNamed()
    {
        Plant("class Part\n{\n    int Most(int asked) => Math.Min(asked, new HostLimits().Engines);\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3" }));
    }

    /// <summary>A limits parameter that may be null is named.</summary>
    [Test]
    public void ALimitsParameterThatMayBeNull_IsNamed()
    {
        Plant("class Part\n{\n    public Part(\n        HostLimits? limits)\n    {\n    }\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:4" }));
    }

    /// <summary>A limits parameter with a default is named.</summary>
    [Test]
    public void ALimitsParameterWithADefault_IsNamed()
    {
        Plant("class Part(\n    HostLimits limits = default)\n{\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:2" }));
    }

    /// <summary>A limits field that may be null is named.</summary>
    [Test]
    public void ALimitsFieldThatMayBeNull_IsNamed()
    {
        Plant("class Part\n{\n    private readonly HostLimits? _host;\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3" }));
    }

    /// <summary>A limit copied out into a field of the part's own by its initializer is named.</summary>
    [Test]
    public void ALimitCopiedOutByAnInitializer_IsNamed()
    {
        Plant("class Part(HostLimits limits)\n{\n    private readonly int _most = limits.Engines;\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3" }));
    }

    /// <summary>A limits property that may be null is named.</summary>
    [Test]
    public void ALimitsPropertyThatMayBeNull_IsNamed()
    {
        Plant("class Part\n{\n    HostLimits? Limits { get; init; }\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3" }));
    }

    /// <summary>A limit copied out into a property of the part's own by its initializer is named.</summary>
    [Test]
    public void ALimitCopiedOutByAPropertyInitializer_IsNamed()
    {
        Plant("class Part(HostLimits limits)\n{\n    int Most { get; } = limits.Engines;\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3" }));
    }

    /// <summary>A nullable limits field given a bare new() is named once, not once for each way it breaks.</summary>
    [Test]
    public void ANullableLimitsFieldMadeByABareNew_IsNamedOnce()
    {
        Plant("class Part\n{\n    private readonly HostLimits? _host = new();\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:3" }));
    }

    /// <summary>A limit copied out into a field of the part's own in its constructor is named.</summary>
    [Test]
    public void ALimitCopiedOutInAConstructor_IsNamed()
    {
        Plant("class Part\n{\n    private readonly int _most;\n\n    public Part(HostLimits limits)\n    {\n"
              + "        _most = limits.Engines;\n    }\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.EqualTo(new[] { "src/Nagwag.A/X.cs:7" }));
    }

    /// <summary>
    /// A part that keeps the limits it was given, reads one where it is needed, hands one to a collaborator, and
    /// builds a collaborator with a limits type's own default passes.
    /// </summary>
    [Test]
    public void APartThatKeepsItsGivenLimits_Passes()
    {
        Plant("class Part(HostLimits limits)\n{\n    private readonly HostLimits _given = limits;\n"
              + "    private readonly Slots _slots = new(limits.Engines);\n    int Most => limits.Engines;\n"
              + "    static Store Make() =>\n        new(HostLimits.Default, 3);\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>A limits type may make its own defaults and its parts'.</summary>
    [Test]
    public void ALimitsTypesOwnParts_Pass()
    {
        Plant("record HostLimits(int Engines)\n{\n    public static HostLimits Default { get; } = new(3);\n"
              + "    public WebLimits Web { get; init; } = new WebLimits();\n}");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>A test builds the limits it means, so a file under tests/ is not read.</summary>
    [Test]
    public void ATestsOwnLimits_Pass()
    {
        Plant("class Bench\n{\n    HostLimits Limits { get; } = new HostLimits(3);\n}",
            "tests/Nagwag.A.Tests/X.cs");

        Assert.That(Problems(CSharpFiles.In(_base)), Is.Empty);
    }

    /// <summary>Writes a C# file into the planted tree, by default in its one project in src/.</summary>
    private void Plant(string code, string path = "src/Nagwag.A/X.cs")
    {
        string full = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, code);
    }

    /// <summary>The path and line of each place in src/ that makes, leaves out or copies out limits.</summary>
    private static List<string> Problems(IEnumerable<CSharpFiles.CSharpFile> files) =>
        files.Where(file => file.Path.StartsWith($"{RepositoryFiles.SourceFolder}/", StringComparison.Ordinal))
            .SelectMany(file => file.Root.DescendantNodes()
                .Where(node => Makes(node) || LeavesOut(node) || CopiesOut(node))
                .Where(node => !InALimitsType(node))
                .Select(node => node.GetLocation().GetLineSpan().StartLinePosition.Line + 1)
                .Distinct()
                .Order()
                .Select(line => $"{file.Path}:{line}"))
            .ToList();

    /// <summary>
    /// Whether the node makes a limits object: <c>new XLimits()</c> anywhere, or <c>new()</c> given to a limits
    /// property, field or local. A parameter's <c>new()</c> is its default, which <see cref="LeavesOut"/> finds.
    /// </summary>
    private static bool Makes(SyntaxNode node) => node switch
    {
        ObjectCreationExpressionSyntax created => IsLimits(created.Type),
        ImplicitObjectCreationExpressionSyntax implied => IsLimits(DeclaredTypeOf(implied)),
        _ => false
    };

    /// <summary>
    /// Whether the node lets a limits object be left out: a limits parameter that may be null or has a default, or a
    /// limits field or property that may be null.
    /// </summary>
    private static bool LeavesOut(SyntaxNode node) => node switch
    {
        ParameterSyntax { Type: { } type } parameter =>
            IsLimits(type) && (type is NullableTypeSyntax || parameter.Default is not null),
        PropertyDeclarationSyntax property => IsLimits(property.Type) && property.Type is NullableTypeSyntax,
        FieldDeclarationSyntax field =>
            IsLimits(field.Declaration.Type) && field.Declaration.Type is NullableTypeSyntax,
        _ => false
    };

    /// <summary>
    /// Whether the node copies a limit out of a limits object into a field or a property that isn't a limits object:
    /// by the field's or the property's initializer, or by an assignment to a field in a constructor.
    /// </summary>
    private static bool CopiesOut(SyntaxNode node) => node switch
    {
        VariableDeclaratorSyntax { Initializer: { } given, Parent: VariableDeclarationSyntax declaration }
            when declaration.Parent is FieldDeclarationSyntax =>
            !IsLimits(declaration.Type) && ReadsLimits(given.Value, node),
        PropertyDeclarationSyntax { Initializer: { } given } property =>
            !IsLimits(property.Type) && ReadsLimits(given.Value, node),
        AssignmentExpressionSyntax { Left: IdentifierNameSyntax target } assigned
            when node.Ancestors().OfType<ConstructorDeclarationSyntax>().Any() =>
            FieldTypeOf(target.Identifier.Text, node) is { } type && !IsLimits(type)
                                                                  && ReadsLimits(assigned.Right, node),
        _ => false
    };

    /// <summary>
    /// Whether the value reads a member of one of the type's limits objects for itself, at any depth: a read handed
    /// to a collaborator's constructor is that collaborator's to keep to.
    /// </summary>
    private static bool ReadsLimits(ExpressionSyntax value, SyntaxNode where)
    {
        var limits = LimitsNamesIn(where);
        return value.DescendantNodesAndSelf().OfType<MemberAccessExpressionSyntax>()
            .Where(read => !read.Ancestors().TakeWhile(above => above != value.Parent)
                .Any(above => above is BaseObjectCreationExpressionSyntax))
            .Any(read => Leftmost(read) is IdentifierNameSyntax name && limits.Contains(name.Identifier.Text));
    }

    /// <summary>
    /// The names in the node's type that hold a limits object: its parameters, a primary constructor's among them,
    /// and its limits fields and properties.
    /// </summary>
    private static HashSet<string> LimitsNamesIn(SyntaxNode where)
    {
        if (where.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault() is not { } type) return [];
        var parameters = type.DescendantNodes().OfType<ParameterSyntax>()
            .Where(parameter => IsLimits(parameter.Type)).Select(parameter => parameter.Identifier.Text);
        var fields = type.Members.OfType<FieldDeclarationSyntax>().Where(field => IsLimits(field.Declaration.Type))
            .SelectMany(field => field.Declaration.Variables.Select(variable => variable.Identifier.Text));
        var properties = type.Members.OfType<PropertyDeclarationSyntax>().Where(property => IsLimits(property.Type))
            .Select(property => property.Identifier.Text);
        return [.. parameters.Concat(fields).Concat(properties)];
    }

    /// <summary>The start of a chain of member reads: <c>limits</c> in <c>limits.Web.PageBytes</c>.</summary>
    private static ExpressionSyntax Leftmost(MemberAccessExpressionSyntax read) =>
        read.Expression is MemberAccessExpressionSyntax inner ? Leftmost(inner) : read.Expression;

    /// <summary>The declared type of the node's type's field of that name, or none when it has no such field.</summary>
    private static TypeSyntax? FieldTypeOf(string name, SyntaxNode where) =>
        where.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault()?.Members.OfType<FieldDeclarationSyntax>()
            .FirstOrDefault(field => field.Declaration.Variables.Any(variable => variable.Identifier.Text == name))
            ?.Declaration.Type;

    /// <summary>The type a <c>new()</c> takes from where it is given: a property's, a field's or a local's.</summary>
    private static TypeSyntax? DeclaredTypeOf(ImplicitObjectCreationExpressionSyntax implied) =>
        implied.Parent?.Parent switch
        {
            PropertyDeclarationSyntax property => property.Type,
            VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax declaration } => declaration.Type,
            _ => null
        };

    /// <summary>Whether a type is a limits type, or one that may be null: its name ends in <c>Limits</c>.</summary>
    private static bool IsLimits(TypeSyntax? type) =>
        (type is NullableTypeSyntax nullable ? nullable.ElementType : type)?.ToString().Split('.').Last()
        .EndsWith("Limits", StringComparison.Ordinal) ?? false;

    /// <summary>Whether the node sits in a limits type, which holds its own defaults and its parts'.</summary>
    private static bool InALimitsType(SyntaxNode node) =>
        node.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault() is { } type
        && type.Identifier.Text.EndsWith("Limits", StringComparison.Ordinal);
}
