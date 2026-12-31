using System.Text.Json;
using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Time;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index;

/// <summary>What stands beside an event's photos: when it began, what noticed it, and what was read on them.</summary>
/// <param name="StartedAt">When it began, in UTC.</param>
/// <param name="NoticedBy">The sensors that noticed it.</param>
/// <param name="LookingModel">The model that read the photos.</param>
/// <param name="ManagerModel">The model that talks with the person.</param>
/// <param name="Photos">The photos, in the order they came in.</param>
internal sealed record KeptEvent(
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset StartedAt,
    NoticingSensors NoticedBy,
    string LookingModel,
    string ManagerModel,
    IReadOnlyList<KeptPhoto> Photos)
{
    /// <summary>The file it stands in.</summary>
    public const string FileName = "what-it-saw.json";

    /// <summary>The file it is written to first, so a write that breaks off never leaves half of one.</summary>
    public const string SavingName = $"{FileName}.saving";

    /// <summary>
    /// The photos that were lost, by their reason. An event kept before these were counted says nothing of them, and
    /// still has to be found to be cleared away.
    /// </summary>
    public IReadOnlyList<PhotoLoss> Lost { get; init; } = [];

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        WriteIndented = true
    };

    /// <summary>Writes it into this folder.</summary>
    /// <param name="folder">The event's folder.</param>
    /// <param name="isFirst">Whether none stands there yet. When one does after all, this throws.</param>
    public void Write(string folder, bool isFirst)
    {
        var saving = Path.Combine(folder, SavingName);
        using (var file = new FileStream(saving, FileMode.Create, FileAccess.Write, FileShare.Read, bufferSize: 0))
        {
            file.Write(JsonSerializer.SerializeToUtf8Bytes(this, Json));
            // On the disk before it takes the old one's place, or a power cut could leave an empty index.
            file.Flush(flushToDisk: true);
        }

        File.Move(saving, Path.Combine(folder, FileName), overwrite: !isFirst);
    }

    /// <summary>The one in this folder; none when what stands there is no whole index of ours.</summary>
    /// <exception cref="IOException">It can't be read now, or isn't there.</exception>
    public static KeptEvent? Read(string folder)
    {
        var bytes = File.ReadAllBytes(Path.Combine(folder, FileName));
        try
        {
            var read = JsonSerializer.Deserialize<KeptEvent>(bytes, Json);
            // The serializer lets a null into a list, and a person may have changed the file.
            return read is not null && read.Photos.All(photo => photo is not null) &&
                   read.Lost.All(loss => loss is not null)
                ? read
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
