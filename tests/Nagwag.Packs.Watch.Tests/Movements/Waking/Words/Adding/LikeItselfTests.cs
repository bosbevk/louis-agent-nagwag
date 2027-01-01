using Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Plainer;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Words.Adding;

/// <summary>That something looks like what it was just called tells nothing.</summary>
public sealed class LikeItselfTests
{
    /// <summary>It goes, and the sentence around it stays whole.</summary>
    [TestCase("The white van, which looks like a white van, drives away.", "The white van drives away.")]
    [TestCase("The fence, which looks like an orange fence, is open.", "The fence is open.")]
    [TestCase("The man in the red coat, who looks like a man in a red coat, waits.", "The man in the red coat waits.")]
    [TestCase("I see the white van, which looks like a van.", "I see the white van.")]
    [TestCase("The van looks like a white van.", "")]
    public void WhatLooksLikeItself_IsNotSaid(string words, string told) =>
        Assert.That(LikeItself.TakeOut(words), Is.EqualTo(told));

    /// <summary>What it says more than that stays.</summary>
    [TestCase("The man, who looks like a policeman, waits.")]
    [TestCase("The woman, who looks like the woman seen before, waits.")]
    [TestCase("The man, who looks like a man from before, waits.")]
    [TestCase("The thing in their hand, which looks like a knife, shines.")]
    [TestCase("The gate looks like it is open.")]
    public void AnyOtherLikeness_Stays(string words) => Assert.That(LikeItself.TakeOut(words), Is.EqualTo(words));
}
