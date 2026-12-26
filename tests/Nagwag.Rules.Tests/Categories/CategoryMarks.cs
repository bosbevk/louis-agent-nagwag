using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Nagwag.Rules.Tests.Categories;

/// <summary>
/// Reads what an attribute bracket says of NUnit's category: an attribute named Integration or Bench, Category by any
/// spelling of its name, and a Category = argument on any attribute. A value that isn't one plain string literal is
/// unreadable, never guessed.
/// </summary>
public static class CategoryMarks
{
    /// <summary>The category that keeps a test out of the unit run, and an attribute's name that sets it.</summary>
    private const string Integration = "Integration";

    /// <summary>The category of a test that drives a real part, and an attribute's name that sets it.</summary>
    private const string Bench = "Bench";

    /// <summary>The short name of the attribute that sets a category, and of the argument that does.</summary>
    private const string CategoryName = "Category";

    /// <summary>What each attribute in one bracket says of the category.</summary>
    public static IEnumerable<CategoryReading> ReadList(AttributeListSyntax list) =>
        list.Attributes.SelectMany(ReadAttribute);

    /// <summary>
    /// What one attribute says of the category: an attribute named Integration or Bench is that mark, Category's one
    /// value is read, and any other attribute is read by its Category = arguments.
    /// </summary>
    private static IEnumerable<CategoryReading> ReadAttribute(AttributeSyntax attribute)
    {
        string name = AttributeSections.NameOf(attribute);
        var arguments = attribute.ArgumentList?.Arguments ?? default;
        if (name is Integration or Bench) return [ReadName(name)];
        if (name == CategoryName) return ReadCategoryValue(arguments);

        return arguments.Where(argument => argument.NameEquals?.Name.Identifier.ValueText == CategoryName)
            .SelectMany(argument => ReadValue(argument.Expression, listed: true));
    }

    /// <summary>Category's one value, given by place or by its parameter's name; anything else is unreadable.</summary>
    private static CategoryReading[] ReadCategoryValue(SeparatedSyntaxList<AttributeArgumentSyntax> arguments) =>
        arguments is [{ NameEquals: null } only]
            ? ReadValue(only.Expression, listed: false)
            : [CategoryReading.Unreadable];

    /// <summary>
    /// What each name in a value says, a list split at its commas. Anything but one plain string literal in its place
    /// is unreadable.
    /// </summary>
    private static CategoryReading[] ReadValue(ExpressionSyntax value, bool listed)
    {
        if (value is not LiteralExpressionSyntax literal || !literal.IsKind(SyntaxKind.StringLiteralExpression))
            return [CategoryReading.Unreadable];

        string text = literal.Token.ValueText;
        string[] names = listed ? text.Split(',') : [text];

        return [.. names.Select(ReadName)];
    }

    /// <summary>What one category's name says, trimmed as NUnit trims it.</summary>
    private static CategoryReading ReadName(string name) => name.Trim() switch
    {
        Integration => CategoryReading.Integration,
        Bench => CategoryReading.Bench,
        _ => CategoryReading.None
    };

    /// <summary>What an attribute says of the Integration and Bench categories.</summary>
    public enum CategoryReading
    {
        None,
        Integration,
        Bench,
        Unreadable
    }
}
