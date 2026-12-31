using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Config.Choices;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Messages.Holes.Scenes;
using Nagwag.Bench.Checks.Messages.Scenes;
using Nagwag.Bench.Checks.Scenes.Asking;
using Nagwag.Bench.Checks.Scenes.Stops;

namespace Nagwag.Bench.Checks.Scenes;

/// <summary>Writes out what would be sent and about what it would cost, and asks nothing.</summary>
public static class SceneShow
{
    /// <summary>How few letters make a token in these scenes: a guess on the dear side until an answer tells.</summary>
    private const int LettersInAToken = 2;

    /// <summary>About how many tokens an answer takes, its thinking counted in.</summary>
    private const int UsualTokensOut = 300;

    /// <summary>Writes each different request to a file of its own in this folder, and says what they cost.</summary>
    public static string Write(TrialPlan plan, string folder, TrialPrice price)
    {
        Directory.CreateDirectory(folder);
        var (about, most) = (0m, 0m);
        foreach (var ask in plan.Asks)
        {
            var messages = SceneRequest.Write(ask);
            PictureGuard.Check(messages);
            about += price.Of(messages.Sum(message => message.Text.Length) / LettersInAToken, UsualTokensOut);
            most += price.MostOf(messages);
            if (ask.Round == 1) File.WriteAllText(Path.Combine(folder, $"{ask.Key}.txt"), Tell(messages));
        }

        var shown = new TrialShownHoles(plan.Asks.Count, folder, Math.Round(about, 3), Math.Round(most, 3),
            Math.Min(most, plan.MostUsd));
        return MessageText.Format(SceneTrialText.Shown, shown);
    }

    /// <summary>The request, word for word, with the tool's own description of itself at the end.</summary>
    private static string Tell(IReadOnlyList<ChatMessage> messages)
    {
        var tool = SceneRequest.OptionsWith(ThinkingEffort.Off).Tools!.OfType<AIFunction>().Single();
        return string.Join("\n\n",
        [
            .. messages.Select(message => $"[{message.Role}]\n{message.Text}"),
            $"[tool {tool.Name}]\n{tool.Description}\n{tool.JsonSchema}"
        ]);
    }
}
