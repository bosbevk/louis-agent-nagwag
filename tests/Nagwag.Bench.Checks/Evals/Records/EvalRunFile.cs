using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nagwag.Bench.Checks.Evals.Records;

/// <summary>The file one run is kept in, named for when it started and what was played.</summary>
public sealed class EvalRunFile
{
    /// <summary>
    /// How a run is written: names in camel case, a choice by its name, and laid out for a person to read.
    /// </summary>
    private static readonly JsonSerializerOptions Written = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        WriteIndented = true
    };

    /// <summary>The file of this run, in this folder, which is made when it isn't there.</summary>
    public EvalRunFile(string folder, EvalRunRecord run)
    {
        Directory.CreateDirectory(folder);
        FullPath = Path.Combine(folder, $"{run.StartedAt:yyyyMMdd-HHmmss}-{run.Conversation.Replace(' ', '-')}.json");
    }

    /// <summary>Where it is.</summary>
    public string FullPath { get; }

    /// <summary>Writes the run as it now stands, over what was written of it before.</summary>
    public void Write(EvalRunRecord run) => File.WriteAllText(FullPath, JsonSerializer.Serialize(run, Written));
}
