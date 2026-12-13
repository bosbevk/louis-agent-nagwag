namespace Nagwag.Rules.Tests.Enums.CaughtCases;

/// <summary>Turns a shade into text through the object it is boxed into, the offence the scan must catch.</summary>
public static class BoxedToString
{
    // The cast is the offence: it makes the compiler box the shade before calling Object's ToString.
    // ReSharper disable once RedundantCast
    /// <summary>The shade's name, read after boxing it.</summary>
    public static string NameOf(Shade shade) => ((object)shade).ToString()!;
}
