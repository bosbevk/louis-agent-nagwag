using System.Text.Encodings.Web;
using System.Text.Json;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Bench.Cli.Photos.Keeping.Scenes;

namespace Nagwag.Bench.Cli.Photos.Keeping.Finding.Scenes;

/// <summary>
/// The scene kept with an event, as far as it may leave the computer. It takes only what was made for a model, never
/// the person's own drawing, and gives nothing of a scene with anything in it that isn't plain.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal static class PlainScene
{
    /// <summary>The longest text in a scene.</summary>
    private const int LongestText = 1000;

    /// <summary>The most letters of one scene. A photo written out in short pieces has more.</summary>
    private const int LongestScene = 64 * 1024;

    /// <summary>What a picture, an address or a path has in it, and a scene never does.</summary>
    private static readonly string[] NeverInAScene = ["data:", "file:", "://", ":\\", "\\\\", "base64"];

    private static readonly JsonSerializerOptions OneLine =
        new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>
    /// The newest look's scene as JSON on one line, without the name of its photo; none when there is none that may be
    /// given.
    /// </summary>
    public static string? ReadJson(EventPaths paths)
    {
        if (EventPlace.Try(() => SceneFiles.FindNewest(paths)) is not { } newest) return null;
        if (newest.Json.ValueKind is not JsonValueKind.Object || !IsPlain(newest.Json)) return null;

        var json = JsonSerializer.Serialize(newest.Json, OneLine);
        return json.Length <= LongestScene ? json : null;
    }

    /// <summary>The simple drawing; none when there is none that may be given.</summary>
    public static string? ReadDrawing(EventPaths paths) =>
        EventPlace.Try(() => SceneFiles.ReadForModel(paths)) is { } text ? SimpleDrawing.Clean(text) : null;

    /// <summary>Whether this text can be a scene's: not too long, and no picture, address or path.</summary>
    public static bool IsPlain(string text) => text.Length <= LongestText &&
        !NeverInAScene.Any(sign => text.Contains(sign, StringComparison.OrdinalIgnoreCase));

    private static bool IsPlain(JsonElement part) => part.ValueKind switch
    {
        JsonValueKind.Object => part.EnumerateObject().All(one => IsPlain(one.Name) && IsPlain(one.Value)),
        JsonValueKind.Array => part.EnumerateArray().All(IsPlain),
        JsonValueKind.String => IsPlain(part.GetString()!),
        _ => true
    };
}
