using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Checks;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Looking;
using Nagwag.Bench.Checks.Looking.Asking;
using Nagwag.Bench.Checks.Looking.Cases;
using Nagwag.Bench.Checks.Messages.Looking;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Replay;
using Nagwag.Bench.Checks.Judging;
using Nagwag.Bench.Checks.Judging.Runs;
using Nagwag.Bench.Checks.Judging.Trial;
using Nagwag.Bench.Checks.Typed;
using Nagwag.Bench.Checks.Typed.Steps;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing.Stops;

// Usage: dotnet run --project tests/Nagwag.Bench.Checks -- evals <id>, -- evals all, -- typed, -- judge trial,
// -- judge trial <id>, -- judge <id>, or -- replay <id>, from the repository's root. Each but the last asks a real
// model, so it costs money, and nothing is asked until all of that is typed.
SettingChoice.TryParse(args.FirstOrDefault(), out ChecksCommand? command);
string[] words = [.. args.Skip(1)];
try
{
    return await (command switch
    {
        ChecksCommand.Evals => PlayAsync(words),
        ChecksCommand.Typed when words is [] => TypeAsync(),
        ChecksCommand.Judge => JudgeAsync(words),
        ChecksCommand.Replay => ReplayAsync(words),
        ChecksCommand.Looks => LooksAsync(words),
        // No conversation is asked for, so this says how to run it.
        _ => PlayAsync([])
    });
}
// The settings are read in more than one place, so any that can't be read are heard here, wherever that shows.
catch (DamagedSettingsException damaged)
{
    return Stop(damaged.Message);
}

// Each of these gives the exit code that says how it went. The stop is heard here for the whole run: the pretend Eye
// never hears one, and the agent's host comes and goes with every play and hears one only while it is up.
static async Task<int> PlayAsync(string[] words)
{
    var asked = AskedEvals.From(words);
    if ((asked.WhyNone ?? EvalsSettings.FindWhatIsMissing()) is { } why) return Stop(why);

    using var stop = new PersonsStop();
    return (int)(await new EvalRun(new LiveBench(), Console.Out).RunAsync(asked.Conversations, stop.Token)).Verdict;
}

static async Task<int> TypeAsync()
{
    if (EvalsSettings.FindWhatIsMissing() is { } missing) return Stop(missing);

    using var stop = new PersonsStop();
    return (int)await new TypedRun(Console.Out).RunAsync(TypedSteps.All, stop.Token);
}

static async Task<int> JudgeAsync(string[] words)
{
    var asked = AskedJudging.From(words);
    if ((asked.WhyNone ?? EvalsSettings.FindWhatIsMissing()) is { } why) return Stop(why);

    using var stop = new PersonsStop();
    using var settings = EvalsSettings.CreateBuilder().Configuration;
    using var judge = LiveJudge.Create(settings);
    if (asked.Plays is { } plays)
        return (int)(await new JudgeRun(judge, Console.Out).RunAsync(plays, stop.Token)).Verdict;

    return (int)(await new JudgeTrial(judge, Console.Out).RunAsync(asked, stop.Token)).Verdict;
}

// It asks no model, so no key is looked for.
static async Task<int> ReplayAsync(string[] words)
{
    var asked = AskedReplay.From(words);
    if (asked.Plays is not { } plays) return Stop(asked.WhyNone);

    using var stop = new PersonsStop();
    return (int)(await new ReplayRun(Console.Out).RunAsync(plays, stop.Token)).Verdict;
}

// A count asks no model, so it looks for no key.
static async Task<int> LooksAsync(string[] words)
{
    var counts = words is [_, "--count"];
    if (words is not [var folder, ..] || (words.Length > 1 && !counts))
        return Stop(MessageText.Format(LookUserText.HowToRun));

    IReadOnlyList<LookCase> cases;
    try
    {
        cases = CaseFile.Read(folder);
    }
    catch (InvalidDataException wrong)
    {
        return Stop(wrong.Message);
    }

    var prices = LookPrices.Load();
    if (counts)
    {
        LookCount.Tell(cases, prices, Console.Out);
        return (int)EvalVerdict.Passed;
    }

    if (EvalsSettings.FindWhatIsMissing() is { } missing) return Stop(missing);

    using var stop = new PersonsStop();
    using var settings = EvalsSettings.CreateBuilder().Configuration;
    using var looker = new LiveLooker(settings, prices);
    return (int)await new LookRun(looker, Console.Out).RunAsync(cases, folder, stop.Token);
}

// Tells the person why nothing was done, and gives the exit code of a run that proved nothing.
static int Stop(string? why)
{
    Console.Error.WriteLine(why);
    return (int)EvalVerdict.Unfinished;
}
