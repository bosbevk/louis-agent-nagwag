using System.Text.RegularExpressions;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.ModelView;
using Nagwag.Bench.Cli.Messages.ModelView.Holes;

namespace Nagwag.Bench.Cli.ModelView.Claims.Words;

/// <summary>What the two sensors answered, in the program's own words, for an answer that has none left.</summary>
internal static partial class SensorWords
{
    /// <summary>Whether one of them notices something.</summary>
    public static bool Notices(string answer) =>
        Radar.Match(answer).Groups["is"].Value is "true" || Heat.Match(answer).Groups["is"].Value is "true";

    /// <summary>What each notices. A sensor that gave no reading is never told as quiet.</summary>
    /// <param name="answer">The answer of the tool that reads them.</param>
    public static string Tell(string answer)
    {
        var (radar, heat) = (Radar.Match(answer), Heat.Match(answer));
        if (!radar.Success || !heat.Success) return MessageText.Format(NowText.NothingToReadBy);

        var metres = new MetresHoles(radar.Groups["metres"].Value);
        var (moves, isWarm) = (radar.Groups["is"].Value is "true", heat.Groups["is"].Value is "true");
        if (!moves && !isWarm) return MessageText.Format(NowText.NeitherNotices);

        string[] said =
        [
            moves ? MessageText.Format(NowText.RadarNotices, metres) : "",
            isWarm ? MessageText.Format(NowText.HeatNotices) : ""
        ];
        return string.Join(' ', said.Where(one => one.Length > 0));
    }

    [GeneratedRegex(@"""radar"":\{""detected"":(?<is>true|false),""metres"":(?<metres>[\d.]+)")]
    private static partial Regex Radar { get; }

    [GeneratedRegex(@"""heat"":\{""detected"":(?<is>true|false)")]
    private static partial Regex Heat { get; }
}
