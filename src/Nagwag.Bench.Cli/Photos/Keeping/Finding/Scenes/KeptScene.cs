using System.Text.Encodings.Web;
using System.Text.Json;
using Nagwag.Bench.Cli.Photos.Keeping.Index;

namespace Nagwag.Bench.Cli.Photos.Keeping.Finding.Scenes;

/// <summary>
/// The scene kept with an event, as far as it may leave the computer. It reads the two files that were made for a model
/// and never the person's own drawing, and it gives neither when there is anything in it that isn't a plain scene.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal static class KeptScene
{
    /// <summary>The most bytes such a file has. A photo written out as letters is larger.</summary>
    private const int MostBytes = 64 * 1024;

    /// <summary>The longest text in a scene.</summary>
    private const int LongestText = 1000;

    /// <summary>What a picture, an address or a path has in it, and a scene never does.</summary>
    private static readonly string[] NeverInAScene = ["data:", "file:", "://", ":\\", "\\\\", "base64"];

    private static readonly JsonSerializerOptions OneLine =
        new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The scene as JSON on one line; none when there is none that may be given.</summary>
    public static string? ReadJson(string folder)
    {
        if (ReadFile(folder, SceneFile.Json) is not { } text) return null;

        try
        {
            using var scene = JsonDocument.Parse(text);
            return IsPlain(scene.RootElement) ? JsonSerializer.Serialize(scene.RootElement, OneLine) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The simple drawing; none when there is none that may be given.</summary>
    public static string? ReadDrawing(string folder) =>
        ReadFile(folder, SceneFile.ForModel) is { } text ? SimpleDrawing.Clean(text) : null;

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

    /// <summary>The text of this file; none when it isn't there, is only a link or is too large.</summary>
    private static string? ReadFile(string folder, string name) => EventPlace.Try(() =>
    {
        var file = new FileInfo(Path.Combine(folder, name));
        if (!file.Exists || file.LinkTarget is not null || file.Length > MostBytes) return null;

        using var reader = new StreamReader(new FileStream(file.FullName, FileMode.Open, FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete));
        return reader.ReadToEnd();
    });
}
