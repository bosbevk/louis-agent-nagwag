using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nagwag.Bench.Checks.Scenes.Kept;

/// <summary>
/// The file the trial is kept in, a line of JSON for each thing that happens. A second start reads it and goes on from
/// there. A line it can't read stops it, since it would lose count of the money.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON goes through records</seealso>
public sealed class TrialFile
{
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        RespectRequiredConstructorParameters = true
    };

    private readonly string _path;
    private readonly List<TrialLine> _lines;

    /// <summary>The trial kept in this file, or a new one when there is none.</summary>
    public TrialFile(string path)
    {
        _path = path;
        _lines = File.Exists(path)
            ? [.. File.ReadLines(path).Select(line => JsonSerializer.Deserialize<TrialLine>(line, Wire)!)]
            : [];
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
    }

    /// <summary>How many requests were sent, over every start.</summary>
    public int Requests => _lines.Count(line => line.Answer is null);

    /// <summary>What they cost, in US dollars. One without an answer counts for the most it can have cost.</summary>
    public decimal SpentUsd => _lines.Index()
        .Where(line => line.Item.Answer is null)
        .Sum(line => _lines.ElementAtOrDefault(line.Index + 1)?.Answer?.Usd ?? line.Item.MostUsd);

    /// <summary>The answers, by their question.</summary>
    public IReadOnlyDictionary<string, TrialAnswer> Answers => _lines.Where(line => line.Answer is not null)
        .ToDictionary(line => line.Key, line => line.Answer!);

    /// <summary>Adds a line. It is on the disk when this returns.</summary>
    public void Add(TrialLine line)
    {
        using (var file = new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.Read))
        {
            file.Write(JsonSerializer.SerializeToUtf8Bytes(line, Wire));
            file.WriteByte((byte)'\n');
            file.Flush(flushToDisk: true);
        }

        _lines.Add(line);
    }
}
