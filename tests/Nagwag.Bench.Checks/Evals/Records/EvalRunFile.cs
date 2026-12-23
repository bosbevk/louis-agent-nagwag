using System.Text.Json;
using System.Text.Json.Serialization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Verdicts;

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

    private readonly string _folder;

    /// <summary>The run as the file holds it.</summary>
    private EvalRunRecord? _saved;

    /// <summary>The file of this run, in this folder. Nothing is written yet.</summary>
    public EvalRunFile(string folder, EvalRunRecord run)
    {
        _folder = folder;
        FullPath = Path.Combine(folder, $"{run.StartedAt:yyyyMMdd-HHmmss}-{run.Conversation.Replace(' ', '-')}.json");
    }

    /// <summary>Where it is.</summary>
    public string FullPath { get; }

    /// <summary>
    /// Saves the run as it now stands, and gives it back. When it can't be saved the run is stopped, with the reason,
    /// and the file stays as it last was.
    /// </summary>
    public EvalRunRecord Save(EvalRunRecord run)
    {
        try
        {
            Write(run);
            _saved = run;
            return run;
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            var notSaved = new NotSavedHoles(refused.Message, FullPath);
            var why = MessageText.Format(ChecksUserText.NotSaved, notSaved);
            return run with { Stopped = run.Stopped is null ? why : $"{run.Stopped}\n{why}" };
        }
    }

    /// <summary>Whether it holds the run just as it stands here.</summary>
    public bool Holds(EvalRunRecord run) => ReferenceEquals(_saved, run);

    /// <summary>Writes the run in the place of what was written of it before.</summary>
    private void Write(EvalRunRecord run)
    {
        Directory.CreateDirectory(_folder);
        // Written whole beside it first, so a disk that fills up halfway spoils only this one.
        var saving = $"{FullPath}.saving";
        File.WriteAllText(saving, JsonSerializer.Serialize(run, Written));
        File.Move(saving, FullPath, overwrite: true);
    }
}
