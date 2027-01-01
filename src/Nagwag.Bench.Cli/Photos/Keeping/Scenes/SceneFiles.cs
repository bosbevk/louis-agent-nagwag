using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Packs.Watch.Movements.Keeping;

namespace Nagwag.Bench.Cli.Photos.Keeping.Scenes;

/// <summary>
/// The scene kept with an event's photos: every look's in one file to look up, and the newest one drawn, once for a
/// model and once for the person.
/// </summary>
/// <param name="paths">Where the event's files lie.</param>
internal sealed class SceneFiles(EventPaths paths)
{
    /// <summary>The most bytes of the drawing. A photo written out as letters is larger.</summary>
    private const int MostDrawn = 64 * 1024;

    /// <summary>The most bytes of all looks together: two thousand at 16 KB each, which is hours of looking.</summary>
    private const int MostLooks = 2000 * 16 * 1024;

    /// <summary>
    /// Windows won't replace a file that somebody reads. So looking a scene up and writing the next one take turns.
    /// </summary>
    private static readonly Lock Turn = new();

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        // "can't" stays readable. No web page shows this file.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly List<KeptScene> _looks = [];

    /// <summary>Adds the scene of a look at this photo, and draws it in place of the one before.</summary>
    public void Add(PhotoScene scene, string photo)
    {
        _looks.Add(KeptScene.Of(scene, photo));
        Write(paths.Scenes, JsonSerializer.SerializeToUtf8Bytes(new KeptScenes(_looks), Json));
        Write(paths.SceneForModel, Encoding.UTF8.GetBytes(scene.ForModel));
        Write(paths.ScenePicture, Encoding.UTF8.GetBytes(scene.ForPerson));
    }

    /// <summary>The scene after the newest look of this event; none when none can be read.</summary>
    /// <exception cref="IOException">The file can't be read now.</exception>
    public static KeptScene? FindNewest(EventPaths paths)
    {
        if (Read(paths.Scenes, MostLooks) is not { } text) return null;

        try
        {
            return JsonSerializer.Deserialize<KeptScenes>(text, Json) is { Scenes: [.., { } newest] } ? newest : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>This event's drawing for a model as it stands now; none when there is none.</summary>
    /// <exception cref="IOException">The file can't be read now.</exception>
    public static string? ReadForModel(EventPaths paths) => Read(paths.SceneForModel, MostDrawn);

    /// <summary>The text of this file; none when it isn't there, is only a link or is too large.</summary>
    private static string? Read(string path, int most)
    {
        lock (Turn)
        {
            var file = new FileInfo(path);
            return file.Exists && file.LinkTarget is null && file.Length <= most
                ? File.ReadAllText(file.FullName)
                : null;
        }
    }

    /// <summary>Writes a file that has its own name only once it is whole.</summary>
    private void Write(string path, byte[] bytes)
    {
        var saving = paths.SavingOf(path);
        File.WriteAllBytes(saving, bytes);
        lock (Turn) File.Move(saving, path, overwrite: true);
    }
}
