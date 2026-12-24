using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Replay;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Checks.Judging;
using Nagwag.Bench.Checks.Judging.Runs;
using Nagwag.Bench.Checks.Judging.Trial;
using Nagwag.Bench.Checks.Typed;
using Nagwag.Bench.Checks.Typed.Steps;
using Nagwag.Bench.Cli.Starting;

// Usage: dotnet run --project tests/Nagwag.Bench.Checks -- evals <id>, -- evals all, -- typed, -- judge trial,
// -- judge trial <id>, -- judge <id>, or -- replay <id>, from the repository's root. Each but the last asks a real
// model, so it costs money, and nothing is asked until all of that is typed.
try
{
    return args is [AskedReplay.Replay, ..] ? await ReplayAsync(args) : await AskAsync(args);
}
// The settings are read in more than one place, so a file that can't be read is heard here, wherever that shows.
catch (DamagedSettingsException damaged)
{
    return Stop(damaged.Message);
}

// Plays a kept run back, and gives the exit code that says how it went. It asks no model, so no key is looked for.
static async Task<int> ReplayAsync(string[] args)
{
    var asked = AskedReplay.From(args);
    if (asked.Plays is not { } plays) return Stop(asked.WhyNone);

    using var stop = new PersonsStop();
    return (int)(await new ReplayRun(Console.Out).RunAsync(plays, stop.Token)).Verdict;
}

// Does what was asked for with a real model, and gives the exit code that says how it went.
static async Task<int> AskAsync(string[] args)
{
    var typed = args is ["typed"];
    var judging = args is [AskedJudging.Judge, ..] ? AskedJudging.From(args) : null;
    var playing = typed || judging is not null ? null : AskedEvals.From(args);
    if ((judging?.WhyNone ?? playing?.WhyNone) is { } why) return Stop(why);

    if (EvalsSettings.FindWhatIsMissing() is { } missing) return Stop(missing);

    // Heard here for the whole run: the hosts beneath it come and go with every play, and each hears a stop only while
    // it is up.
    using var stop = new PersonsStop();
    if (judging is not null)
    {
        using var settings = EvalsSettings.CreateBuilder().Configuration;
        using var judge = LiveJudge.Create(settings);
        if (judging.Plays is { } plays)
            return (int)(await new JudgeRun(judge, Console.Out).RunAsync(plays, stop.Token)).Verdict;

        return (int)(await new JudgeTrial(judge, Console.Out).RunAsync(judging, stop.Token)).Verdict;
    }

    if (playing is null) return (int)await new TypedRun(Console.Out).RunAsync(TypedSteps.All, stop.Token);

    var run = await new EvalRun(new LiveBench(), Console.Out).RunAsync(playing.Conversations, stop.Token);
    return (int)run.Verdict;
}

// Tells the person why nothing was done, and gives the exit code of a run that proved nothing.
static int Stop(string? why)
{
    Console.Error.WriteLine(why);
    return (int)EvalVerdict.Unfinished;
}
