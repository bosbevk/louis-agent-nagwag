namespace Nagwag.Rules.Tests.Enums.CaughtCases;

/// <summary>Turns a shade into text the plain way, which the compiler writes as a constrained call.</summary>
public static class ConstrainedToString
{
    /// <summary>The shade's name, from its own ToString.</summary>
    public static string NameOf(Shade shade) => shade.ToString();

    /// <summary>The shade's name, written into a string with a plus.</summary>
    public static string Labelled(Shade shade) => "a" + shade;
}
