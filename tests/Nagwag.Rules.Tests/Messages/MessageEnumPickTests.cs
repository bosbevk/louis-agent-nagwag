using LouisAgent.Abstractions.Testing.Messages;
using Nagwag.Rules.Tests.Enums.CaughtCases;
using Nagwag.Rules.Tests.Messages.CaughtCases;
using Nagwag.Rules.Tests.Strays;

namespace Nagwag.Rules.Tests.Messages;

/// <summary>
/// The planted samples prove what each check catches and what the picking and the guard see, each on its own sample.
/// </summary>
public sealed class MessageEnumPickTests
{
    /// <summary>Every sample, so a check is shown to name its own sample among the others.</summary>
    private static readonly Type[] Samples =
    [
        typeof(WrongHolesMessage), typeof(UnnamedHolesMessage), typeof(UndescribedMessage),
        typeof(DescribedStray), typeof(Shade)
    ];

    /// <summary>A holes record that lacks a hole is named by the holes check and by no other.</summary>
    [Test]
    public void ARecordLackingAHole_IsCaughtOnlyByTheHolesCheck()
    {
        var samples = MessageEnums.Pick(Samples);

        Assert.Multiple(() =>
        {
            Assert.That(MessageHoles.FindProblems(samples), Has.Some.Contain("WrongHolesMessage.LacksAHole"));
            Assert.That(MessageHoles.FindMissing(samples), Has.None.Contain("WrongHolesMessage.LacksAHole"));
        });
    }

    /// <summary>A template with holes and no record is named by the missing-record check and by no other.</summary>
    [Test]
    public void AHoleWithNoRecord_IsCaughtOnlyByTheMissingRecordCheck()
    {
        var samples = MessageEnums.Pick(Samples);

        Assert.Multiple(() =>
        {
            Assert.That(MessageHoles.FindMissing(samples), Has.Some.Contain("UnnamedHolesMessage.HasNoRecord"));
            Assert.That(MessageHoles.FindProblems(samples), Has.None.Contain("UnnamedHolesMessage.HasNoRecord"));
        });
    }

    /// <summary>An enum in a Messages namespace is picked even when no member has a [Description].</summary>
    [Test]
    public void AnEnumInAMessagesNamespace_IsPickedWithNoDescription() =>
        Assert.That(MessageEnums.Pick(Samples), Does.Contain(typeof(UndescribedMessage)));

    /// <summary>An enum outside a Messages namespace is never picked, however it is made.</summary>
    [Test]
    public void AnEnumOutsideAMessagesNamespace_IsNotPicked() =>
        Assert.That(MessageEnums.Pick(Samples),
            Does.Not.Contain(typeof(DescribedStray)).And.Not.Contain(typeof(Shade)));

    /// <summary>An enum outside a Messages namespace with a [Description] member is named.</summary>
    [Test]
    public void ADescribedEnumOutsideAMessagesNamespace_IsNamed() =>
        Assert.That(MessageEnums.FindStrays(Samples), Has.Some.Contain(nameof(DescribedStray)));

    /// <summary>A plain enum outside a Messages namespace, with no text and no such ending, is left alone.</summary>
    [Test]
    public void APlainEnumOutsideAMessagesNamespace_IsNotNamed() =>
        Assert.That(MessageEnums.FindStrays(Samples), Has.None.Contain(nameof(Shade)));

    /// <summary>An enum inside a Messages namespace is never named as a stray.</summary>
    [Test]
    public void AnEnumInAMessagesNamespace_IsNotNamed() =>
        Assert.That(MessageEnums.FindStrays(Samples), Has.None.Contain(nameof(UndescribedMessage)));
}
