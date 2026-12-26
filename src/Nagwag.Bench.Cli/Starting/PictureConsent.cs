using Microsoft.Extensions.Configuration;

namespace Nagwag.Bench.Cli.Starting;

/// <summary>
/// Whether the person lets a picture go to Claude when they ask what the camera sees. Only their own settings say so,
/// and no tool can change those.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public static class PictureConsent
{
    /// <summary>The setting that gives it.</summary>
    public const string Setting = "Pictures:GoToClaude";

    /// <summary>
    /// Whether these settings give it, in the one word true. A setting that is missing, or holds anything else, is a
    /// no.
    /// </summary>
    // Not bound as an option, since that would stop the program on a word it can't read, where this has to stay off.
    public static bool IsGiven(IConfiguration settings) => bool.TryParse(settings[Setting], out var given) && given;
}
