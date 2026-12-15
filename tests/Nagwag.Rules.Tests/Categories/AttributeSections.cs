using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Nagwag.Rules.Tests.Categories;

/// <summary>
/// Reads the attributes of a C# syntax tree by their short names, and whether one makes a method a test. The parser
/// keeps strings and comments apart from code, so a test named in either is none.
/// </summary>
public static class AttributeSections
{
    /// <summary>The ending an attribute's class name has and its use may leave off.</summary>
    private const string AttributeEnding = "Attribute";

    /// <summary>NUnit's seven attributes that make a method a test; a parameter's [Values] alone makes none.</summary>
    private static readonly HashSet<string> TestNames =
        ["Test", "TestCase", "TestCaseSource", "Theory", "Combinatorial", "Pairwise", "Sequential"];

    /// <summary>Whether any attribute in the tree makes a method a test.</summary>
    public static bool HoldsATest(SyntaxNode root) =>
        root.DescendantNodes().OfType<AttributeListSyntax>().Any(NamesATest);

    /// <summary>Whether one of the attributes in this bracket makes a method a test.</summary>
    public static bool NamesATest(AttributeListSyntax list) =>
        list.Attributes.Any(attribute => TestNames.Contains(NameOf(attribute)));

    /// <summary>
    /// One attribute's short name: "method: NUnit.Framework.TestAttribute(1)" is "Test", and "TestCase&lt;int&gt;(1)"
    /// is "TestCase".
    /// </summary>
    public static string NameOf(AttributeSyntax attribute)
    {
        string name = SimpleNameOf(attribute.Name);

        return name.EndsWith(AttributeEnding, StringComparison.Ordinal) ? name[..^AttributeEnding.Length] : name;
    }

    /// <summary>
    /// The last name of a name written out, with no namespace or type before it: "Process" in
    /// "System.Diagnostics.Process", and "SetCategory" in "data?.SetCategory".
    /// </summary>
    public static string SimpleNameOf(SyntaxNode written) => written switch
    {
        QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
        AliasQualifiedNameSyntax aliased => aliased.Name.Identifier.ValueText,
        MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText,
        MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
        SimpleNameSyntax simple => simple.Identifier.ValueText,
        _ => ""
    };
}
