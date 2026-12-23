using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Checks.Typed;
using Nagwag.Bench.Checks.Typed.Steps;

// Usage: dotnet run --project tests/Nagwag.Bench.Checks -- evals <id>, -- evals all, or -- typed, from the repository's
// root. Each asks the real model, so it costs money, and nothing is asked until all of that is typed.
var asked = args is ["typed"] ? null : AskedEvals.From(args);
if (asked?.WhyNone is { } why) return Stop(why);

var bench = new LiveBench();
if (bench.FindWhatIsMissing() is { } missing) return Stop(missing);

// Heard here for the whole run: the hosts beneath it come and go with every play, and each hears a stop only while it
// is up.
using var stop = new PersonsStop();
if (asked is null) return (int)await new TypedRun(Console.Out).RunAsync(TypedSteps.All, stop.Token);

var run = await new EvalRun(bench, Console.Out).RunAsync(asked.Conversations, stop.Token);
return (int)run.Verdict;

// Tells the person why nothing was asked, and gives the exit code of a run that proved nothing.
static int Stop(string why)
{
    Console.Error.WriteLine(why);
    return (int)EvalVerdict.Unfinished;
}
