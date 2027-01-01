using Nagwag.Packs.Watch.Movements.Waking.Following.News;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Choices;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.News;

/// <summary>What of a model's words about a packet may be told of the one person in it.</summary>
public sealed class PacketWordsTests
{
    /// <summary>A step is told by its own word. One a model can't see in a few photos is left out.</summary>
    [TestCase(DoingKind.PicksUp, DoingWho.Only, "a crate", "picks up a crate")]
    [TestCase(DoingKind.PicksUp, DoingWho.Animal, "a bone", "")]
    [TestCase(DoingKind.WalksIn, DoingWho.Only, "", "")]
    [TestCase(DoingKind.StaysStill, DoingWho.Only, "by the gate", "")]
    public void AStep_IsToldByItsOwnWord(DoingKind kind, DoingWho who, string what, string told)
    {
        var answer = Answer("unclear") with { Steps = [new DoingStep(who, kind, 1, 2, what)] };

        Assert.That(PacketWords.TellDoes(answer), Is.EqualTo(told));
    }

    /// <summary>What goes on now is told without "the person", and never that they move or stand still.</summary>
    [TestCase("The person opens the gate.", "opens the gate")]
    [TestCase("A man is climbing the wall.", "is climbing the wall")]
    [TestCase("The person is standing still.", "")]
    [TestCase("The woman walks to the left", "")]
    [TestCase("A person stands still on the wooden bridge.", "")]
    [TestCase("The person stands still facing away.", "")]
    [TestCase("The person stays still near the fence.", "")]
    [TestCase("The person remains still looking towards the camera.", "")]
    [TestCase("The person opens the gate and walks to the left.", "opens the gate")]
    [TestCase("The person walks to the left and opens the gate.", "opens the gate")]
    [TestCase("The person stands with a box and a bag.", "")]
    [TestCase("The person moves a box from left to right.", "")]
    [TestCase("A person is visible.", "")]
    [TestCase("Nothing changed.", "")]
    [TestCase("", "")]
    public void WhatGoesOnNow_IsToldWithoutWho(string now, string told) =>
        Assert.That(PacketWords.TellDoes(Answer(now)), Is.EqualTo(told));

    /// <summary>Whoever writes of it reads nothing of walking either, and who does what stays clear.</summary>
    [TestCase("A person stands still on the wooden bridge.", null)]
    [TestCase("The person stands still facing away.", null)]
    [TestCase("A man walks to the left, a woman opens the gate.", "a woman opens the gate.")]
    [TestCase("The woman opens the gate.", "The woman opens the gate.")]
    public void WhoeverWritesOfIt_ReadsNothingOfWalking(string now, string? left)
    {
        var answer = Answer(now) with { Steps = [new DoingStep(DoingWho.Only, DoingKind.StaysStill, 1, 6, "")] };

        Assert.That(PacketWords.LeaveOutMoving(answer)?.Now, Is.EqualTo(left));
    }

    /// <summary>With no answer there is nothing to tell.</summary>
    [Test]
    public void WithoutAnAnswer_NothingIsTold() => Assert.That(PacketWords.TellDoes(null), Is.Empty);

    private static DoingReading Answer(string now) => new([], now, DoingSeen.Clear);
}
