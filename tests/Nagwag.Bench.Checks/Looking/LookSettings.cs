using LouisAgent.Core.Config.Choices;

namespace Nagwag.Bench.Checks.Looking;

/// <summary>What the model trial asks, how often, and the most it may spend.</summary>
public static class LookSettings
{
    /// <summary>The models, in the order they are asked.</summary>
    public static IReadOnlyList<string> Models { get; } =
        ["claude-haiku-5-5", "claude-sonnet-5-6", "claude-opus-5-6"];

    /// <summary>How hard each of them thinks.</summary>
    public const ThinkingEffort Effort = ThinkingEffort.Medium;

    /// <summary>How often each case is asked, with the story and without.</summary>
    public const int Times = 3;

    /// <summary>The most tokens one answer may take, its thinking among them.</summary>
    public const int MostAnswerTokens = 4_000;

    /// <summary>The most the whole run may spend, in US dollars.</summary>
    public const decimal MostUsd = 10m;

    /// <summary>How many failed calls in a row end the run.</summary>
    public const int FailuresThatEndIt = 3;

    /// <summary>The prices of the models above, beside the program.</summary>
    public const string PricesFile = "looks-prices.json";
}
