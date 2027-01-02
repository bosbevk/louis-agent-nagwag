using System.Text.RegularExpressions;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding;

/// <summary>
/// Says an AI's words as somebody at the window would: "on the right", and not "on the right side of the frame". A
/// model writes of the picture it looked at, and the person asked about their own place.
/// </summary>
internal static partial class ViewWords
{
    private const RegexOptions Options =
        RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant;

    private const string PictureWord = "(?:frame|image|picture|photo|scene)";

    /// <summary>These words with no picture in them, nor anybody who looks at one.</summary>
    public static string Mend(string words)
    {
        var told = Sides.Replace(words, "${side}");
        // Somebody is in a corner of a picture, and on the left of a place.
        told = Corners.Replace(told, "on the ${side}");
        told = Opening.Replace(told, found => found.Groups["first"].Value.ToUpperInvariant());
        // "A man is in the scene" says that he is there, and "a man waits in the scene" that he waits.
        told = InPicture.Replace(told, found => found.Groups["is"] is { Success: true } verb ? $"{verb} there" : "");
        told = LeftPicture.Replace(told, "${verb}");
        // Whatever still names one is said of the place, so no news is lost with the word.
        return Picture.Replace(Viewer.Replace(told, "the camera"), "the place");
    }

    /// <summary>A side of the picture: "the right side of the frame", and not "the right side of the gate".</summary>
    [GeneratedRegex("""
        (?<side>\b(?:left|right|middle|centre|center|top|bottom|edge|back|front|foreground|background))
        (?:[-\ ]hand)?(?:\s+(?:side|part|edge|half|corner))?\s+of\s+the\s+
        (?:(?:camera|video)\s+)?(?:frame|image|picture|photo|scene|view|screen)\b
        """, Options)]
    private static partial Regex Sides { get; }

    /// <summary>"In the left" at the end of a part, and not "in the left hand".</summary>
    [GeneratedRegex(@"\bin\s+the\s+(?<side>left|right)(?=\s*(?:[,.;]|$))", Options)]
    private static partial Regex Corners { get; }

    /// <summary>"The image shows a man" and "In the image, a man", and not "A man is in the image".</summary>
    [GeneratedRegex($$"""
        (?<=^|[.!?]\s)(?:the\s+{{PictureWord}}\s+shows\s+(?:that\s+)?|in\s+the\s+{{PictureWord}}\s*,?\s+)(?<first>\w)
        """, Options)]
    private static partial Regex Opening { get; }

    /// <summary>"A man in the scene" or "away from viewer", and not "in the frame of the door".</summary>
    [GeneratedRegex($$"""
        (?:(?<is>\b(?:is|are|was|were|isn't|aren't)(?:\s+(?:now|still|not|also|both|currently|no\s+longer))?)
              \s+(?:in|within) |
           ,?\s+(?:currently\s+)?(?:in|within|from))
        \s+(?:(?:the\s+)?(?:{{PictureWord}}|viewer)|the\s+view)\b(?!\s+of\b)
        """, Options)]
    private static partial Regex InPicture { get; }

    /// <summary>"Has left the frame", and not "has left the gate".</summary>
    [GeneratedRegex($$"""
        \b(?<verb>left|leaves?|leaving|exit(?:s|ed|ing)?|enter(?:s|ed|ing)?)\s+the\s+{{PictureWord}}\b
        """, Options)]
    private static partial Regex LeftPicture { get; }

    /// <summary>"Towards the viewer" or "towards viewer", and not "the view".</summary>
    [GeneratedRegex(@"\b(?:the\s+)?viewer\b", Options)]
    private static partial Regex Viewer { get; }

    /// <summary>"The scene" or "the frame", and not "the frame of the door" or "the door frame".</summary>
    [GeneratedRegex(@"\bthe\s+(?:frame|image|scene)\b(?!\s+of\b)", Options)]
    private static partial Regex Picture { get; }
}
