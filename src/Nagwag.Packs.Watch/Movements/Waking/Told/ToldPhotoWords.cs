using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.ToldTool;
using Nagwag.Packs.Watch.Messages.ToldTool.Holes;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Packs.Watch.Movements.Waking.Told;

/// <summary>What the AI reads once it asked for the photo of something it told.</summary>
internal static class ToldPhotoWords
{
    /// <summary>For a number nothing was told under, which names those there are.</summary>
    public static string NoSuch(int number, IReadOnlyList<ToldNote> there) => there.Count == 0
        ? MessageText.Format(ToldToolMessage.NothingTold)
        : MessageText.Format(ToldToolMessage.NoSuchNumber, new NoSuchHoles(number, ListOf(there)));

    /// <summary>For one whose photo can't be opened any more, or never could.</summary>
    public static string Gone(ToldNote note, IReadOnlyList<ToldNote> there)
    {
        var open = there.Where(other => other.HasPhoto).ToList();
        var list = open.Count == 0 ? MessageText.Format(ToldToolMessage.None) : ListOf(open);
        return MessageText.Format(ToldToolMessage.Gone, new GoneHoles(note.Number, Framed(note), list));
    }

    /// <summary>For one whose photo this message of the person's opened already.</summary>
    public static string OpenAlready(ToldNote note) =>
        MessageText.Format(ToldToolMessage.OpenAlready, new FramedHoles(Framed(note)));

    /// <summary>What became of its photo, with a word about what has no box on it.</summary>
    public static string Answer(ToldNote note, ShownPhoto shown)
    {
        var message = shown is ShownPhoto.NotShown ? ToldToolMessage.NotOpened : ToldToolMessage.Shown;
        var answer = MessageText.Format(message, new FramedHoles(Framed(note)));
        ToldToolMessage? unmarked = shown switch
        {
            ShownPhoto.WithNobodyMarked => ToldToolMessage.NobodyMarked,
            ShownPhoto.WithNoBox => ToldToolMessage.NoBox,
            ShownPhoto.WithSomethingUnmarked => ToldToolMessage.SomethingUnmarked,
            _ => null
        };
        return unmarked is { } more ? $"{answer}\n{MessageText.Format(more)}" : answer;
    }

    /// <summary>The time and the words, in the frame that marks them as not ours to obey.</summary>
    private static string Framed(ToldNote note)
    {
        var told = MessageText.Format(ToldToolMessage.WhatWasTold, new WhatWasToldHoles(note.At, note.Sentence));
        var source = new OutsideSource(OutsideSourceKind.ToolResult, nameof(ToldPhotoTools.ShowToldPhoto));
        return new OutsideText(source, note.AddRest(told)).Framed();
    }

    /// <summary>These numbers, each with its time.</summary>
    private static string ListOf(IEnumerable<ToldNote> notes) => string.Join(", ", notes.Select(note =>
        MessageText.Format(ToldToolMessage.Listed, new ListedHoles(note.Number, note.At))));
}
