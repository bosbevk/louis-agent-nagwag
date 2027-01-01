using Nagwag.Bench.Cli.ModelView.Claims.Finding;

namespace Nagwag.Bench.Cli.Tests.ModelView.Claims.Finding;

/// <summary>What somebody held, wore or did on an earlier day is answered from a new look at the kept photo.</summary>
public sealed class EarlierQuestionTests
{
    /// <summary>The look is called with the question and the day, whatever the model says without it.</summary>
    [TestCase("what was the man in the blue shirt holding yesterday?", "what was the man in the blue shirt holding?",
        "yesterday")]
    [TestCase("Last night, what did the woman in the red dress wear on her feet?",
        "what did the woman in the red dress wear on her feet?", "last night")]
    [TestCase("was the guy in the black coat carrying a bag on 2026-12-30?",
        "was the guy in the black coat carrying a bag?", "2026-12-30")]
    [TestCase("can you tell me what the man in the blue shirt did on friday?",
        "can you tell me what the man in the blue shirt did?", "friday")]
    public async Task AnEarlierDay_IsLookedAtAgain(string line, string question, string day)
    {
        using var chat = new GuardedChat("He held a phone, I think.", "A torch.") { Line = line };

        Assert.That(await chat.AskAsync(), Is.EqualTo("A torch."));
        Assert.That(chat.Calls, Is.EqualTo(new[] { $"ask {question} {day}" }));
    }

    /// <summary>A question of today, for photos, of the watchman or of nobody by their looks goes as before.</summary>
    [TestCase("what are they holding?")]
    [TestCase("what was the man in the blue shirt holding today?")]
    [TestCase("show me all photos of the man holding a bag yesterday")]
    [TestCase("what were you doing yesterday?")]
    [TestCase("what was in his hands last night?")]
    [TestCase("what happened yesterday?")]
    public void AnyOtherLine_IsNone(string line) =>
        Assert.That(EarlierQuestion.Has(new AskedLine(line)), Is.False);
}
