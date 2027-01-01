using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Checks;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Evals.Replay;
using Nagwag.Bench.Checks.Judging;
using Nagwag.Bench.Checks.Judging.Runs;
using Nagwag.Bench.Checks.Judging.Trial;
using Nagwag.Bench.Checks.Looks;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes;
using Nagwag.Bench.Checks.Messages.Warming;
using Nagwag.Bench.Checks.Scenes;
using Nagwag.Bench.Checks.Scenes.Kept;
using Nagwag.Bench.Checks.Scenes.Telling;
using Nagwag.Bench.Checks.Timing;
using Nagwag.Bench.Checks.Typed;
using Nagwag.Bench.Checks.Typed.Steps;
using Nagwag.Bench.Checks.Unpacking;
using Nagwag.Bench.Checks.Visits;
using Nagwag.Bench.Checks.Warming;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Launching;
using Nagwag.Bench.Cli.Reaching;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;
using Nagwag.Bench.Testing.Stops;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Spotter.RfDetr;

// Usage: dotnet run --project tests/Nagwag.Bench.Checks -- evals <id>, -- evals all, -- typed, -- judge trial,
// -- judge trial <id>, -- judge <id>, -- looks <folder>, -- scenes, -- scenes ask, -- scenes ask gemma,
// -- scenes count, -- scenes count gemma, each of the scenes also with two forms after it, such as json+svg, or one
// form and an effort, such as json off, -- visits <folder> <count> <way> <numbers> <results>, -- replay <id>,
// -- runtime <wheel>, -- timing <photos> <finder> <threads>, or -- warming <minutes> <log>, from the repository's root.
// Each but "scenes", its count, Gemma and the last five asks a model that costs money, and nothing is asked until all
// of that is typed.
SettingChoice.TryParse(args.FirstOrDefault(), out ChecksCommand? command);
string[] words = [.. args.Skip(1)];
try
{
    return await (command switch
    {
        ChecksCommand.Evals => PlayAsync(words),
        ChecksCommand.Typed when words is [] => TypeAsync(),
        ChecksCommand.Judge => JudgeAsync(words),
        ChecksCommand.Looks when words is [var folder] => LookAsync(folder),
        ChecksCommand.Visits => VisitAsync(words),
        ChecksCommand.Scenes when words is ["ask", .. var chosen] && TrialPlan.Find(chosen) is var (plan, asked) =>
            AskScenesAsync(plan, asked),
        ChecksCommand.Scenes when words is ["count", .. var chosen] && TrialPlan.Find(chosen) is var (plan, asked) =>
            Task.FromResult(CountScenes(plan, asked)),
        ChecksCommand.Scenes when TrialPlan.Find(words) is var (plan, asked) && asked == SceneModel.Haiku =>
            Task.FromResult(ShowScenes(plan)),
        ChecksCommand.Replay => ReplayAsync(words),
        ChecksCommand.Runtime => UnpackAsync(words),
        ChecksCommand.Timing => TimeAsync(words),
        ChecksCommand.Warming => WarmAsync(words),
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

static async Task<int> LookAsync(string folder)
{
    var asked = AskedPhotos.From(folder);
    if ((asked.WhyNone ?? EvalsSettings.FindWhatIsMissing()) is { } why) return Stop(why);

    using var stop = new PersonsStop();
    using var settings = EvalsSettings.CreateBuilder(out var limits).Configuration;
    var reader = LiveReader.Create(settings);
    using var model = reader.Model;
    return (int)await new LooksTry(reader, limits.Reading, Console.Out).RunAsync(asked, stop.Token);
}

// It asks the model on this computer alone, so it costs nothing and no key is looked for.
static async Task<int> VisitAsync(string[] words)
{
    var asked = AskedVisits.From(words);
    if (asked.WhyNone is { } why) return Stop(why);

    using var stop = new PersonsStop();
    return (int)await new VisitsRun(Console.Out).RunAsync(asked, stop.Token);
}

// It asks no model either.
static int ShowScenes(TrialPlan plan)
{
    using var settings = SceneSettings.Read(SceneModel.Haiku);
    var folder = Path.Combine(SceneSettings.Folder, "requests");
    Console.WriteLine(SceneShow.Write(plan, folder, SceneSettings.FindPrice(settings, SceneModel.Haiku)));
    return (int)EvalVerdict.Passed;
}

// It asks nothing and writes nothing. Without a form named, it sets all of them side by side too, and with an effort
// named it sets that one beside the model's usual one.
static int CountScenes(TrialPlan plan, SceneModel asked)
{
    var kept = new TrialFile(Path.Combine(SceneSettings.Folder, plan.FileOf(asked)));
    Console.WriteLine(TrialReport.Tell(plan, kept.Answers));
    if (plan.Effort is { } effort)
        Console.WriteLine($"\n{EffortTable.Tell(plan, effort, asked, SceneSettings.Folder)}");
    if (plan == TrialPlan.EachForm) Console.WriteLine($"\n{TrialMatrix.Tell(asked, SceneSettings.Folder)}");
    return (int)EvalVerdict.Passed;
}

static async Task<int> AskScenesAsync(TrialPlan plan, SceneModel asked)
{
    using var settings = SceneSettings.Read(asked);
    if (BenchComposition.FindMissingKey(settings) is { } key)
        return Stop(MessageText.Format(ChecksUserText.NoKey, new NoKeyHoles(key)));

    using var stop = new PersonsStop();
    var reader = SceneSettings.CreateModel(settings, asked);
    using var model = reader.Model;
    var kept = new TrialFile(Path.Combine(SceneSettings.Folder, plan.FileOf(asked)));
    return (int)await new SceneTrial(model, asked, plan, SceneSettings.FindPrice(settings, asked), kept, Console.Out)
        .RunAsync(stop.Token);
}

// It asks no model, so no key is looked for.
static async Task<int> ReplayAsync(string[] words)
{
    var asked = AskedReplay.From(words);
    if (asked.Plays is not { } plays) return Stop(asked.WhyNone);

    using var stop = new PersonsStop();
    return (int)(await new ReplayRun(Console.Out).RunAsync(plays, stop.Token)).Verdict;
}

// It asks no model either. The folder it fills is the person's own, on this computer.
static async Task<int> UnpackAsync(string[] words)
{
    using var stop = new PersonsStop();
    var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    return await RuntimeCommand.RunAsync(words, localData, Console.Out, stop.Token);
}

// It asks no model but the person finder, on this computer.
static async Task<int> TimeAsync(string[] words)
{
    var asked = AskedTiming.From(words);
    if (asked.WhyNone is { } why) return Stop(why);

    using var stop = new PersonsStop();
    return (int)await new TimingRun(Console.Out, MakeAsync, RunningEye.IsThere, TimeProvider.System)
        .RunAsync(asked, stop.Token);

    async Task<ISpotter> MakeAsync(int threads, CancellationToken stopping)
    {
        var limits = new RfDetrLimits(threads);
        return await RfDetrSpotterMaker.MakeAsync(asked.Model, limits, _ => { }, stopping);
    }
}

// It asks no model, and the real Eye is only read, over the chat's own kind of line.
static async Task<int> WarmAsync(string[] words)
{
    if (AskedWarming.From(words) is not { } asked) return Stop(MessageText.Format(WarmingUserText.HowTo));

    LoopbackBypassProxy.Use();
    using var settings = EvalsSettings.CreateBuilder(out var limits).Configuration;
    var eye = BenchComposition.FindAddressToAsk(settings);
    var lineTo = EyeLineOptions.ReadFrom(settings);
    var ssh = SshCommand.Find(Environment.SystemDirectory, Environment.GetEnvironmentVariable("PATH"),
        Environment.CurrentDirectory);
    await using var line = EyeLine.ForThisComputer(eye, lineTo);
    if (ssh is null || await line.OpenAsync() is not (LineOutcome.Opened or LineOutcome.AlreadyOpen))
        return Stop(MessageText.Format(WarmingUserText.NotReached));

    line.Keep();
    using var stop = new PersonsStop();
    var pi = new PiAsker(ssh, lineTo, asked.Log);
    return (int)await new WarmingRun(Console.Out, ReadHealthAsync, pi.AskAsync, TimeProvider.System)
        .RunAsync(asked.Minutes, stop.Token);

    async Task<HealthReply?> ReadHealthAsync() => (await EyeHealthReader.ReadAsync(eye, limits.Health)).Health;
}

// Tells the person why nothing was done, and gives the exit code of a run that proved nothing.
static int Stop(string? why)
{
    Console.Error.WriteLine(why);
    return (int)EvalVerdict.Unfinished;
}
