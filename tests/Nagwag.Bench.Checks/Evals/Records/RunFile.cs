using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Verdicts;

namespace Nagwag.Bench.Checks.Evals.Records;

/// <summary>The file one run is kept in, named for when it started and what it was of.</summary>
public sealed class RunFile<TRun> where TRun : class, IKeptRun<TRun>
{
    private readonly string _folder;

    /// <summary>The run as the file holds it.</summary>
    private TRun? _saved;

    /// <summary>The file of this run, in this folder. Nothing is written yet.</summary>
    public RunFile(string folder, TRun run)
    {
        _folder = folder;
        FullPath = Path.Combine(folder, $"{run.StartedAt:yyyyMMdd-HHmmss}-{run.Name}.json");
    }

    /// <summary>Where it is.</summary>
    public string FullPath { get; }

    /// <summary>
    /// Saves the run as it now stands, and gives it back. When it can't be saved the run is stopped, with the reason,
    /// and the file stays as it last was.
    /// </summary>
    public TRun Save(TRun run)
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
            return run.Stop(MessageText.Format(ChecksUserText.NotSaved, notSaved));
        }
    }

    /// <summary>Whether it holds the run just as it stands here.</summary>
    public bool Holds(TRun run) => ReferenceEquals(_saved, run);

    /// <summary>Writes the run in the place of what was written of it before.</summary>
    private void Write(TRun run)
    {
        Directory.CreateDirectory(_folder);
        // Written whole beside it first, so a disk that fills up halfway spoils only this one.
        var saving = $"{FullPath}.saving";
        File.WriteAllText(saving, KeptRuns.Write(run));
        File.Move(saving, FullPath, overwrite: true);
    }
}
