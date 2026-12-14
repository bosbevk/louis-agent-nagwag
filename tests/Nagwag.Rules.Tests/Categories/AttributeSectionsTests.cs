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
        Assert.That(HoldsATest($"class C {{ {attributes} void M() {{ }} }}"), Is.True);

    /// <summary>A test named in a comment or a string, a fixture, and a parameter's values make no test.</summary>
    [TestCase("// [Test]\n void M() { }")]
    [TestCase("string s = \"[Test]\";")]
    [TestCase("[TestFixture] class D { }")]
    [TestCase("void M([Values(1, 2)] int a) { }")]
    public void WhatIsNoTestAttribute_IsNoTest(string member) =>
        Assert.That(HoldsATest($"class C {{ {member} }}"), Is.False);

    /// <summary>An attribute's short name leaves out its target, namespace, type arguments and ending.</summary>
    [TestCase("method: NUnit.Framework.TestAttribute(1)", "Test")]
    [TestCase("global::NUnit.Framework.CategoryAttribute(\"x\")", "Category")]
    [TestCase(" TestCase<int>(1)", "TestCase")]
    [TestCase("Category", "Category")]
    public void AnAttributesName_IsItsShortName(string attribute, string name) =>
        Assert.That(AttributeSections.NameOf(attribute), Is.EqualTo(name));

    /// <summary>Whether any section of the source, blanked, names a test.</summary>
    private static bool HoldsATest(string source)
    {
        string code = CodeWithoutLiterals.Blank(source);

        return AttributeSections.Find(code).Any(section => AttributeSections.NamesATest(code, section));
    }
}
