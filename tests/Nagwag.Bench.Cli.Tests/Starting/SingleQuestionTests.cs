using Nagwag.Bench.Cli.Starting;

namespace Nagwag.Bench.Cli.Tests.Starting;

/// <summary>
/// The program tells one question from a whole chat as the framework does, since a chat takes its photos along when it
/// ends and a single question leaves its own.
/// </summary>
public sealed class SingleQuestionTests
{
    /// <summary>Only words are a question. With none, or a blank in their place, it is a chat.</summary>
    [TestCase(false, TestName = "NoArgument_IsAChat")]
    [TestCase(false, "", TestName = "AnEmptyArgument_IsAChat")]
    [TestCase(false, " \t", TestName = "ABlankArgument_IsAChat")]
    [TestCase(true, "take a picture", TestName = "AQuestion_IsOne")]
    public void OnlyWords_AreASingleQuestion(bool single, params string[] args) =>
        Assert.That(SingleQuestion.IsIn(args), Is.EqualTo(single));
}
