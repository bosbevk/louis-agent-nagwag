using System.Reflection;
using LouisAgent.Abstractions.Testing.Messages;

namespace Nagwag.Rules.Tests.Messages;

/// <summary>
/// Every message enum of our own code has a text for each member, well-formed holes, and a holes record where its
/// template has holes. An enum named for messages must sit in a Messages folder, or none of this would see it.
/// </summary>
public sealed class MessageEnumsTests
{
    /// <summary>
    /// The src assemblies that use the framework's messages, which are expected to hold message enums.
    /// </summary>
    private static readonly Assembly[] MessageAssemblies =
        [.. MessageEnums.LoadSourceAssemblies().Where(assembly => MessageEnums.UsesMessages(assembly.Location))];

    /// <summary>Every message enum in those assemblies.</summary>
    private static readonly Type[] SourceMessageEnums =
        [.. MessageEnums.Pick(MessageAssemblies.SelectMany(assembly => assembly.GetTypes()))];

    /// <summary>Each assembly that uses the framework's messages has at least one message enum to check.</summary>
    [Test]
    public void EveryAssemblyUsingMessages_HasAMessageEnum()
    {
        var withNone = MessageAssemblies
            .Where(assembly => MessageEnums.Pick(assembly.GetTypes()).Count == 0)
            .Select(assembly => assembly.GetName().Name);

        Assert.That(withNone, Is.Empty, "its message enums must sit in a Messages namespace");
    }

    /// <summary>A holes record names exactly the holes of its template.</summary>
    [Test]
    public void EveryHolesRecord_MatchesItsTemplate() =>
        AssertNoProblems(MessageHoles.FindProblems(SourceMessageEnums), "fix the holes record's properties");

    /// <summary>A template with holes names the record that fills them.</summary>
    [Test]
    public void EveryTemplateWithHoles_NamesItsRecord() =>
        AssertNoProblems(MessageHoles.FindMissing(SourceMessageEnums), "name it with [Holes(typeof(…Holes))]");

    /// <summary>Every member has a text of its own.</summary>
    [Test]
    public void EveryMember_HasATextOfItsOwn() =>
        AssertNoProblems(MessageTemplates.FindAbsent(SourceMessageEnums), "give each a [Description]");

    /// <summary>Every brace in a template belongs to a named hole.</summary>
    [Test]
    public void EveryTemplate_HasOnlyWellFormedNamedHoles() =>
        AssertNoProblems(MessageTemplates.FindMalformed(SourceMessageEnums), "every brace belongs to a named hole");

    /// <summary>An enum with a text or named for one lives in a Messages folder of its project.</summary>
    [Test]
    public void NoTextEnum_SitsOutsideAMessagesFolder() =>
        AssertNoProblems(
            MessageEnums.FindStrays(MessageEnums.LoadSourceAssemblies().SelectMany(assembly => assembly.GetTypes())),
            "move it into its project's Messages/ folder");

    /// <summary>Fails with the problem lines joined under the advice, or passes when there are none.</summary>
    private static void AssertNoProblems(IReadOnlyList<string> problems, string advice) =>
        Assert.That(problems, Is.Empty, $"{advice}:\n  {string.Join("\n  ", problems)}");
}
