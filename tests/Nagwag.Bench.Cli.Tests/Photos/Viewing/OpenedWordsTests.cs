using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Bench.Cli.Tests.Photos.Viewing;

/// <summary>What the person reads beside a photo: what has no mark, and that its marks came later.</summary>
public sealed class OpenedWordsTests
{
    /// <summary>What has no mark is one sentence, and marks that came later say so before it.</summary>
    [TestCase(true, "the cat", "Here it is with the marks. I couldn't point at the cat.")]
    [TestCase(false, "the cat", "I couldn't point at the cat.")]
    [TestCase(false, "", "I couldn't point at everything on the photo.")]
    public void WhatHasNoMark_IsOneSentence(bool isMarked, string unmarked, string said) =>
        Assert.That(
            OpenedWords.TellFollowed(new OpenedPhoto(ShownPhoto.WithSomethingUnmarked, isMarked, unmarked)),
            Is.EqualTo(said));

    /// <summary>With a mark on everything there is only the line of the marks, and nothing beside the photo.</summary>
    [Test]
    public void WithAMarkOnEverything_NothingIsLacking()
    {
        var opened = new OpenedPhoto(ShownPhoto.Shown, IsMarked: true);

        Assert.That((OpenedWords.TellFollowed(opened), OpenedWords.TellUnmarked(opened)),
            Is.EqualTo(("Here it is with the marks.", (string?)null)));
    }
}
