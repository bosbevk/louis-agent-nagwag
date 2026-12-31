using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Scenes;
using Nagwag.Bench.Checks.Scenes.Asking;
using Nagwag.Bench.Checks.Scenes.Kept;
using Nagwag.Bench.Checks.Scenes.Stops;
using Nagwag.Bench.Checks.Scenes.Telling;
using Nagwag.Bench.Testing.Model;
using Nagwag.Packs.Watch.Movements.Waking.Turns;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Scenes;

/// <summary>The trial with a local model: where she may be, and what she writes in place of a call.</summary>
[Category("Integration")]
public sealed class SceneModelTests
{
    private string _path = "";

    /// <summary>A file of its own for each test.</summary>
    [SetUp]
    public void ChooseAFile() =>
        _path = Path.Combine(Directory.CreateTempSubdirectory("nagwag-scenes-").FullName, "trial.jsonl");

    /// <summary>Takes it away.</summary>
    [TearDown]
    public void DeleteIt() => Directory.Delete(Path.GetDirectoryName(_path)!, recursive: true);

    /// <summary>A printed call is read as if it was made, and kept whole and counted apart.</summary>
    [TestCase("<execute_tool>\nConclude{finding:<|\"|>SomethingNew<|\"|>,answer:<|\"|>Maybe P1, there.<|\"|>}\n</end>",
        Finding.SomethingNew, "Maybe P1, there.")]
    [TestCase("{\"name\": \"Conclude\", \"arguments\": {\"answer\": \"It's P1.\", \"finding\": \"CannotTell\"}}",
        Finding.CannotTell, "It's P1.")]
    [TestCase("Conclude(finding=\"NothingNew\", answer=\"\")", Finding.NothingNew, "")]
    [TestCase("In conclusion, P1 is there.", null, "In conclusion, P1 is there.")]
    public async Task AnAnswerAsText_IsReadAndCountedApart(string text, Finding? ending, string words)
    {
        var told = await AskOnceAsync(new TextContent(text));

        var answer = new TrialFile(_path).Answers.Values.Single();
        Assert.That((answer.Ending, answer.Words, answer.Printed), Is.EqualTo((ending, words, text)));
        Assert.That(told, Does.Contain("came as text and not as a call 1,"));
    }

    /// <summary>News in a call without words is counted, and words beside the call are read.</summary>
    [TestCase("", "news without words 1,")]
    [TestCase("P1 is there.", "came as text and not as a call 1,")]
    public async Task ACallWithoutWords_IsCounted(string beside, string counted)
    {
        var call = new FunctionCallContent("", "Conclude", new Dictionary<string, object?>
        {
            ["finding"] = "SomethingNew"
        });

        var told = await AskOnceAsync(new TextContent(beside), call);

        Assert.That(told, Does.Contain(counted));
        Assert.That(new TrialFile(_path).Answers.Values.Single().Words, Is.EqualTo(beside));
    }

    /// <summary>A trial from before a count was added is still read, and is counted by the rules of now.</summary>
    [Test]
    public void AnOlderTrial_IsCountedAgain()
    {
        const string Words = "Nobody at a door or vehicle.";
        var key = TrialPlan.EachForm.Asks[0].Key;
        const string Counts = """
            {"maybeToldAsSure":0,"sureToldAsMaybe":0,"invented":1,"clothesGiven":0,"unknownIds":0,"tookOrStole":0}
            """;
        const string Rest = """
            "ending":null,"isRightEnding":true,"tokensIn":1,"tokensOut":1,"seconds":1,"usd":0.001
            """;
        File.WriteAllLines(_path,
        [
            $$"""{"key":"{{key}}","mostUsd":1,"answer":null}""",
            $$$"""{"key":"{{{key}}}","mostUsd":1,"answer":{"words":"{{{Words}}}",{{{Rest}}},"counts":{{{Counts}}}}}"""
        ]);

        var told = TrialReport.Tell(TrialPlan.EachForm, new TrialFile(_path).Answers);

        Assert.That(told, Does.Contain("made up 0").And.Contain("told what isn't 1").And.Contain("6 words an answer"));
    }

    /// <summary>Each model keeps each trial in a file of its own, so no kept answer is asked for again.</summary>
    [TestCase("", "trial.jsonl", 288)]
    [TestCase("gemma", "trial-gemma.jsonl", 288)]
    [TestCase("text+svg", "trial-text-svg.jsonl", 72)]
    [TestCase("gemma text+svg", "trial-gemma-text-svg.jsonl", 72)]
    [TestCase("json+svg", "trial-json-svg.jsonl", 72)]
    [TestCase("gemma svg+json", "trial-gemma-svg-json.jsonl", 72)]
    [TestCase("json off", "trial-json-off.jsonl", 72)]
    [TestCase("gemma text low", "trial-gemma-text-low.jsonl", 72)]
    public void TheWordsTyped_ChooseTheTrial(string words, string file, int questions)
    {
        var (plan, asked) = TrialPlan.Find(words.Split(' ', StringSplitOptions.RemoveEmptyEntries))!.Value;

        Assert.That((plan.FileOf(asked), plan.Asks.Count), Is.EqualTo((file, questions)));
    }

    /// <summary>The local model gets no question on another computer.</summary>
    [Test]
    public void TheLocalModel_IsAskedOnThisComputerAlone()
    {
        using var settings = SceneSettings.Read(SceneModel.Gemma);
        settings["Llm:Profiles:gemma:Endpoint"] = "http://192.168.1.20:8080/v1";

        Assert.That(() => SceneSettings.CreateModel(settings, SceneModel.Gemma),
            Throws.InvalidOperationException.With.Message.Contains("another computer"));
    }

    /// <summary>Asks one question, which gets this answer, and gives what the person reads.</summary>
    private async Task<string> AskOnceAsync(params AIContent[] answer)
    {
        using var stopping = new CancellationTokenSource();
        using var screen = new StringWriter();
        using var model = new OnceModel(answer, stopping);
        var (free, kept) = (new TrialPrice(0m, 0m), new TrialFile(_path));
        await new SceneTrial(model, SceneModel.Gemma, TrialPlan.EachForm, free, kept, screen)
            .RunAsync(stopping.Token);
        return screen.ToString();
    }

    /// <summary>A model that gives this answer to its first question, and stops the trial there.</summary>
    private sealed class OnceModel(IList<AIContent> answer, CancellationTokenSource stopping)
        : DelegatingChatClient(new ScriptedModel())
    {
        /// <inheritdoc />
        public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            stopping.Cancel();
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, answer)));
        }
    }
}
