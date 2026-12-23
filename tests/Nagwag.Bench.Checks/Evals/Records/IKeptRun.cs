namespace Nagwag.Bench.Checks.Evals.Records;

/// <summary>A run that is kept in a file of its own, whatever kind of run it is.</summary>
/// <typeparam name="TRun">The run's own type.</typeparam>
public interface IKeptRun<out TRun> where TRun : IKeptRun<TRun>
{
    /// <summary>What the run was of, which its file is named for.</summary>
    string Name { get; }

    /// <summary>When it started.</summary>
    DateTimeOffset StartedAt { get; }

    /// <summary>The run, stopped for this reason, beside any it was stopped for before.</summary>
    TRun Stop(string why);
}
