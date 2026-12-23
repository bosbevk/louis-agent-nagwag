using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Stops;
using Nagwag.Bench.Checks.Messages;

// Usage: dotnet run --project tests/Nagwag.Bench.Checks -- evals, from the repository's root. It asks the real model,
// so it costs money, and it does nothing until that last word is typed.
if (args is not ["evals"]) return Stop(MessageText.Format(ChecksUserText.HowToRun));

var bench = new LiveBench();
if (bench.FindWhatIsMissing() is { } missing) return Stop(missing);

// Heard here for the whole run: the hosts beneath it come and go with every play, and each hears a stop only while it
// is up.
using var stop = new PersonsStop();
var run = await new EvalRun(bench, Console.Out).RunAsync(MoveNineLeft.Conversation, stop.Token);
return (int)run.Verdict;

// Tells the person why nothing was asked, and gives the exit code of a run that proved nothing.
static int Stop(string why)
{
    Console.Error.WriteLine(why);
    return (int)EvalVerdict.Unfinished;
}
