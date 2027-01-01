using System.Text.RegularExpressions;

namespace Nagwag.Bench.Cli.ModelView.Claims.Finding;

/// <summary>Finds the sentences that say how the Eye is: how warm, if its camera works, or that all is good.</summary>
internal static partial class HealthClaims
{
    /// <summary>Whether this sentence says so. A question and an angle to turn to are none.</summary>
    public static bool IsIn(string sentence)
    {
        var said = sentence.Trim();
        return !said.EndsWith('?') && !Turn.IsMatch(said) && (Heat.IsMatch(said) || Works.IsMatch(said));
    }

    /// <summary>A number of degrees, or that it is warm or cool in there.</summary>
    [GeneratedRegex(@"\d\s*(?:°|degrees?\b)|\btemperature\b|\b(?:warm|hot|cool|cold)\s+(?:in there|inside)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Heat { get; }

    [GeneratedRegex(
        @"\b(?:camera|eye|sensors?|radar|systems?|parts?|everything|all)\s+(?:still\s+)?" +
        @"(?:works?\b|(?:is|are)\s+(?:all\s+)?(?:well|good|fine|ok(?:ay)?|broken|working)\b)|" +
        @"\ball good\b|\bI(?:'m| am)\s+(?:doing\s+)?(?:well|good|fine|ok(?:ay)?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Works { get; }

    /// <summary>Degrees the camera turns by, or faces.</summary>
    [GeneratedRegex(@"\b(?:pan|tilt|turn(?:s|ed|ing)?|faces?|facing|left|right|angles?|range)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Turn { get; }
}
