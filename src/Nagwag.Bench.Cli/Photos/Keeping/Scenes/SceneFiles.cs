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

    /// <summary>The newest scene on the person's own background. No model ever gets it.</summary>
    public const string ForPerson = "scene.svg";

    private const string Saving = ".saving";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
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

    /// <summary>Writes a file that has its own name only once it is whole.</summary>
    private void Write(string name, byte[] bytes)
    {
        var saving = Path.Combine(folder, $"{name}{Saving}");
        File.WriteAllBytes(saving, bytes);
        File.Move(saving, Path.Combine(folder, name), overwrite: true);
    }
}
