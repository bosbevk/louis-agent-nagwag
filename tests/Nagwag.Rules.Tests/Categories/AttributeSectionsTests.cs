using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Nagwag.Rules.Tests.Categories;

/// <summary>
/// The reader finds a test by any of NUnit's seven builders, however its attribute is written, and only in code: a
/// test named in a comment or a string, a fixture's attribute and a parameter's values make none.
/// </summary>
public sealed class AttributeSectionsTests
{
    /// <summary>Each of NUnit's ways of making a test is read as one, beside a target, a namespace or others.</summary>
    [TestCase("[Order(1), Test]")]
    [TestCase("[method: NUnit.Framework.TestAttribute]")]
    [TestCase("[TestCase<int>(1)]")]
    [TestCase("[Combinatorial]")]
    [TestCase("[TestCaseSource(nameof(X))]")]
    [TestCase("[Pairwise]")]
    [TestCase("[Sequential]")]
    [TestCase("[Theory]")]
    public void ATestAttribute_IsATest(string attributes) =>
        Assert.That(AttributeSections.HoldsATest(Parse($"class C {{ {attributes} void M() {{ }} }}")), Is.True);

    /// <summary>A test named in a comment or a string, a fixture, and a parameter's values make no test.</summary>
    [TestCase("// [Test]\n void M() { }")]
    [TestCase("string s = \"[Test]\";")]
    [TestCase("[TestFixture] class D { }")]
    [TestCase("void M([Values(1, 2)] int a) { }")]
    public void WhatIsNoTestAttribute_IsNoTest(string member) =>
        Assert.That(AttributeSections.HoldsATest(Parse($"class C {{ {member} }}")), Is.False);

    /// <summary>
    /// A test named inside a raw, an interpolated raw, a verbatim or an interpolated string, its holes too, beside a
    /// char holding a quote, in a block or a line comment, or after two slashes inside a string, is never read as
    /// code, and the attribute that follows in code still is.
    /// </summary>
    [TestCase("string a = \"\"\"\n    [Test] \"\" done\n    \"\"\";")]
    [TestCase("string a = $\"\"\"say {Name(\"}[Test]\")} \"\" done\"\"\"; string b = $$\"\"\"{ {{x}} } [Test]\"\"\";")]
    [TestCase("string a = @\"say \"\"[Test]\"\" C:\\\"; string b = \"a\\\"[Test]\";")]
    [TestCase("string a = $\"{map[\"[Test]\"]} and {Pick(\"}\")} {{[Test]}}\"; string b = $@\"{x} \"\"[Test]\"\"\";")]
    [TestCase("char q = '\"'; char e = '\\''; string s = \"[Test]\";")]
    [TestCase("/* [Test]\n still */ // [Test] void M() { }\n")]
    [TestCase("string u = \"http://x\";")]
    public void ATestNamedInALiteralOrAComment_IsNeverCode(string member)
    {
        var root = Parse($"class C {{ {member} [Order(1)] void Run() {{ }} }}");

        var names = root.DescendantNodes().OfType<AttributeSyntax>().Select(AttributeSections.NameOf);

        Assert.Multiple(() =>
        {
            Assert.That(root.GetDiagnostics(), Is.Empty, "the sample parses cleanly");
            Assert.That(names, Is.EqualTo(new[] { "Order" }));
        });
    }

    /// <summary>An attribute's short name leaves out its target, namespace, type arguments and ending.</summary>
    [TestCase("method: NUnit.Framework.TestAttribute(1)", "Test")]
    [TestCase("global::NUnit.Framework.CategoryAttribute(\"x\")", "Category")]
    [TestCase(" TestCase<int>(1)", "TestCase")]
    [TestCase("Category", "Category")]
    public void AnAttributesName_IsItsShortName(string attribute, string name)
    {
        var written = Parse($"[{attribute}] class C {{ }}").DescendantNodes().OfType<AttributeSyntax>().Single();

        Assert.That(AttributeSections.NameOf(written), Is.EqualTo(name));
    }

    /// <summary>The syntax tree of a sample of code.</summary>
    private static SyntaxNode Parse(string source) => CSharpSyntaxTree.ParseText(source).GetRoot();
}
