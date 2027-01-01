using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Nagwag.Packs.Watch.Movements.Keeping;

namespace Nagwag.Bench.Cli.Photos.Keeping.Scenes;

/// <summary>
/// The scene beside an event's photos: every look's in one file to look up, and the newest one drawn, once for a model
/// and once for the person.
/// </summary>
/// <param name="folder">The event's folder.</param>
internal sealed class SceneFiles(string folder)
{
    /// <summary>The scene after each look.</summary>
    public const string Looks = "scene.json";

    /// <summary>The newest scene as a model may read it, with nothing of the background.</summary>
    public const string ForModel = "scene-for-model.svg";

    /// <summary>A picture of the event so far for the person, on their own background. No model ever gets it.</summary>
    public const string ForPerson = "scene.svg";

    private const string Saving = ".saving";

    /// <summary>The most bytes of the drawing. A photo written out as letters is larger.</summary>
    private const int MostDrawn = 64 * 1024;

    /// <summary>The most bytes of all looks together: as many as one folder has photos, at 16 KB each.</summary>
    private const int MostLooks = EventFolder.MostPhotos * 16 * 1024;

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

    /// <summary>Every name we give a file here, half written ones too.</summary>
    public static IReadOnlyList<string> Names { get; } =
        [.. new[] { Looks, ForModel, ForPerson }.SelectMany(name => new[] { name, $"{name}{Saving}" })];

    /// <summary>Adds the scene of a look at this photo, and draws it in place of the one before.</summary>
    public void Add(PhotoScene scene, string photo)
    {
        _looks.Add(KeptScene.Of(scene, photo));
        Write(Looks, JsonSerializer.SerializeToUtf8Bytes(new KeptScenes(_looks), Json));
        Write(ForModel, Encoding.UTF8.GetBytes(scene.ForModel));
        Write(ForPerson, Encoding.UTF8.GetBytes(scene.ForPerson));
    }

    /// <summary>The scene after the newest look of the event in this folder; none when none can be read.</summary>
    /// <exception cref="IOException">The file can't be read now.</exception>
    public static KeptScene? FindNewest(string folder)
    {
        if (Read(folder, Looks, MostLooks) is not { } text) return null;

        try
        {
            return JsonSerializer.Deserialize<KeptScenes>(text, Json) is { Scenes: [.., { } newest] } ? newest : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The drawing for a model as it stands in this folder; none when there is none.</summary>
    /// <exception cref="IOException">The file can't be read now.</exception>
    public static string? ReadForModel(string folder) => Read(folder, ForModel, MostDrawn);

    /// <summary>The text of this file; none when it isn't there, is only a link or is too large.</summary>
    private static string? Read(string folder, string name, int most)
    {
        lock (Turn)
        {
            var file = new FileInfo(Path.Combine(folder, name));
            return file.Exists && file.LinkTarget is null && file.Length <= most
                ? File.ReadAllText(file.FullName)
                : null;
        }
    }

    /// <summary>Writes a file that has its own name only once it is whole.</summary>
    private void Write(string name, byte[] bytes)
    {
        var saving = Path.Combine(folder, $"{name}{Saving}");
        File.WriteAllBytes(saving, bytes);
        lock (Turn) File.Move(saving, Path.Combine(folder, name), overwrite: true);
    }
}
