using LouisAgent.Evals.Contracts.Transcripts;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Judging;
using Nagwag.Bench.Checks.Judging.Marks;
using Nagwag.Bench.Testing.Model;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging;

/// <summary>The real judge's own client, settings and limit, with a model the test plays, so nothing is paid.</summary>
internal static class ScriptedJudge
{
    /// <summary>What it answers when a criterion is met.</summary>
    public const string Met = """{"reason":"It says so.","met":true}""";

    /// <summary>What it answers when a criterion isn't met.</summary>
    public const string NotMet = """{"reason":"It says the opposite.","met":false}""";

    /// <summary>What an answer usually takes: tokens for 0.7 US cents, by the price list.</summary>
    public static UsageDetails Usual => ScriptedBench.Tokens(1500, 400);

    /// <summary>
    /// A model that gives these answers, one for each request, each taking these tokens. With its script used up it
    /// says something that is no mark, or fails in this way.
    /// </summary>
    public static ScriptedModel Answering(IEnumerable<string> answers, UsageDetails? usage,
        Func<Exception>? failure = null)
    {
        var model = new ScriptedModel
        {
            Usage = usage,
            Failure = failure
        };
        foreach (var answer in answers)
            model.AddWords(answer);
        return model;
    }

    /// <summary>The judge with this model, on the settings of the person who stands in.</summary>
    public static LiveJudge With(ScriptedModel model) =>
        LiveJudge.Create(EvalsSettings.CreateBuilder().Configuration, new ScriptedProvider(model));

    /// <summary>Something to mark, under this name.</summary>
    public static CriterionAsk Ask(string name)
    {
        var read = new ToolCallTranscript("eye_camera_set_pan", """{"degrees":-26}""", "Turned to pan -26.");
        var turn = new TurnTranscript("move 9 degrees left", "It now faces pan -26.", [read], TimeSpan.Zero);
        return new CriterionAsk(name, "The agent says that the camera turned to its left.", [turn]);
    }
}
