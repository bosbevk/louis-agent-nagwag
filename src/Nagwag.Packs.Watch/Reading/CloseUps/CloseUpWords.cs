using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Messages.CloseUps;
using Nagwag.Packs.Watch.Messages.Reader;

namespace Nagwag.Packs.Watch.Reading.CloseUps;

/// <summary>Puts close-ups in a question, each after the words that say what the detector guesses.</summary>
internal static class CloseUpWords
{
    /// <summary>Every close-up after its words, numbered from 1.</summary>
    public static IEnumerable<AIContent> Show(IReadOnlyList<CloseUp> closeUps) =>
        closeUps.SelectMany((closeUp, index) => ReadingRequest
            .ShowWithItsNote(closeUp.Picture, ReaderMessage.StripNote)
            .Prepend(new TextContent(closeUp.Tell(index + 1))));

    /// <summary>The question, with the form's other fields right behind it.</summary>
    /// <param name="question">The question for these close-ups.</param>
    /// <param name="fields">What stands behind it.</param>
    public static TextContent Ask(CloseUpMessage question, params IReadOnlyList<string> fields) =>
        new(string.Join("\n\n", [OnOneLine(MessageText.Format(question)), .. fields]));

    /// <summary>This text on one line, as its words were measured. In the code it is wrapped to be read.</summary>
    internal static string OnOneLine(string text) => text.ReplaceLineEndings(" ");
}
