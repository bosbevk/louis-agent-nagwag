using LouisAgent.Abstractions.Messages;
using LouisAgent.Abstractions.Packs;
using LouisAgent.Core.Prompting.Headers;
using Nagwag.Bench.Checks.Messages.Scenes;
using Nagwag.Bench.Cli;

namespace Nagwag.Bench.Checks.Scenes.Asking;

/// <summary>
/// The night watchman's instructions as they are with a scene: the shipped file, with only the parts changed that speak
/// of a picture, of looking and of names. When that file changes under it, it stops instead of guessing.
/// </summary>
internal static class WatchmanVoice
{
    private const string VoiceFile = "agents/awake/voice.md";
    private const string PrinciplesFile = "shared/principles.md";

    /// <summary>What each heading of the file starts with.</summary>
    private const string Heading = "\n## ";

    /// <summary>The whole system prompt, the framework's principles first.</summary>
    public static string Write() => $"{Tidy(PromptCatalog.Get(PrinciplesFile)!.Body)}\n\n{Change(ReadShipped())}";

    /// <summary>The shipped instructions with the changed parts in their places.</summary>
    internal static string Change(string shipped)
    {
        var parts = shipped.Split(Heading);
        var kept = parts.Select(part => part.Split('\n')[0] switch
        {
            "Each time you are woken" => ChangeSteps(part),
            "Look again" => MessageText.Format(SceneVoiceText.TheScene),
            // The trials ask with words of their own on the scene, so an answer that was kept stays comparable.
            "The scene" or "Look closer" => "",
            "What you call people" => MessageText.Format(SceneVoiceText.WhatYouCallThem),
            "How you say it" => MessageText.Format(SceneVoiceText.HowYouSayIt),
            _ => part
        }).Where(part => part.Length > 0).ToList();
        if (kept.Count != parts.Length - 2) throw Outgrown();

        // Its examples call somebody by a name, and here the program writes the names.
        return string.Join(Heading, kept.Select(Tidy).Select(part => $"{part}\n")).Replace("Man 1", "P1").TrimEnd();
    }

    /// <summary>Its steps, without the two that are about looking.</summary>
    private static string ChangeSteps(string part)
    {
        int[] at = [.. Enumerable.Range(1, 4).Select(step => part.IndexOf($"\n{step}. ", StringComparison.Ordinal))];
        if (at.Contains(-1)) throw Outgrown();

        var first = MessageText.Format(SceneVoiceText.FirstStep);
        return $"{part[..at[0]]}\n{first}{part[at[1]..at[2]]}\n3. {part[(at[3] + "\n4. ".Length)..]}";
    }

    private static string ReadShipped()
    {
        var prompts = EmbeddedPrompts.Of(typeof(BenchComposition).Assembly);
        using var file = prompts.GetFileInfo(VoiceFile).CreateReadStream();
        using var reader = new StreamReader(file);
        // The header between its two lines of dashes is for the framework, not for the model.
        return reader.ReadToEnd().ReplaceLineEndings("\n").Split("\n---\n", 2)[1];
    }

    private static string Tidy(string words) => words.ReplaceLineEndings("\n").Trim();

    private static InvalidOperationException Outgrown() =>
        new(MessageText.Format(SceneTrialText.VoiceOutgrown));
}
