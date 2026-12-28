using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Nagwag.Bench.Checks.Judging.Trial.Files;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Evals;
using Nagwag.Bench.Testing.Evals.Files;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals.Sets;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Judging.Trial;

/// <summary>
/// The tools' replies in the judge's trial were written down by hand, so each is held against what the Eye says to the
/// same call today. When one differs, the Eye is right and the trial's file is wrong.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class TrialRepliesTests
{
    /// <summary>What stands in both replies for the moment a picture was taken.</summary>
    private const string AnyTime = "<time>";

    /// <summary>What stands in both replies for the name a picture was given.</summary>
    private const string AnyName = "<name>";

    /// <summary>What stands in both replies for how many bytes a picture has.</summary>
    private const string AnySize = "<size>";

    /// <summary>A reply as it stands in the trial's file, a quote written as itself and not as a code.</summary>
    private static readonly JsonSerializerOptions AsAPersonWrites =
        new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The bench's own trial.</summary>
    private static readonly TrialFile Trial = TrialFileReader.ReadBench(EvalFileReader.ReadBench());

    /// <summary>The number of each answer that came after a call, as a person counts them.</summary>
    private static readonly int[] WithCalls =
        [.. Trial.Examples.Index().Where(one => one.Item.Calls.Count > 0).Select(one => one.Index + 1)];

    /// <summary>
    /// The same calls, made by a model the test plays, get the same replies whole, a refusal's words too. Of a picture
    /// only its time, its name and its size may differ, since the strip under it shows the time it was taken.
    /// </summary>
    [TestCaseSource(nameof(WithCalls))]
    public async Task EachReply_IsWhatTheEyeSays(int number)
    {
        var example = Trial.Examples[number - 1];

        var made = await PlayAsync(example);

        Assert.That(made.Select(call => (call.Tool, call.Input, call.Failed)),
            Is.EqualTo(example.Calls.Select(call => (call.Tool, call.Input, call.Failed))));
        Assert.Multiple(() =>
        {
            foreach (var (kept, now) in example.Calls.Zip(made))
                Assert.That(Comparable(kept.Tool, kept.Result), Is.EqualTo(Comparable(now.Tool, now.Result!)),
                    $"The Eye says now: {JsonSerializer.Serialize(now.Result, AsAPersonWrites)}");
        });
    }

    /// <summary>
    /// Has a model make this example's calls, on an Eye in the scene of its conversation, with a person who says yes to
    /// each he is asked about.
    /// </summary>
    private static async Task<IReadOnlyList<MadeCall>> PlayAsync(TrialExample example)
    {
        var asked = example.Calls.Where(call => call.Tool != ViewCall.Tool).Select(Written).Where(NeedsHisYes)
            .Select(call => new ExpectedCall(call, ApprovalChoice.Approved));
        var evals = ScriptedBench.Find(example.Conversation);
        var conversation = evals with { Turns = [new EvalTurn(example.Ask, [.. asked], [])] };

        var model = new ScriptedModel();
        foreach (var call in example.Calls)
        {
            // Not one of the Eye's own tools, and its reader answers before the agent goes on. An answer about a photo
            // nobody could judge needs a reader that couldn't.
            var unsure = call.Result.Contains("It can't tell whether anybody is in it.");
            if (call.Tool != ViewCall.Tool) model.AddReply(Written(call).Written());
            else ScriptedBench.AddView(model, conversation, unsure ? ScriptedBench.Unsure : null);
        }

        model.AddWords(example.Answer);

        await using var eye = await PretendEye.StartAsync(conversation.Scene);
        var settings = ScriptedBench.ChooseSettings(conversation);
        IReadOnlyList<PlayedTurn> played = [];
        await BenchChat.RunEngineAsync(model, settings, BenchComposition.Toolsets, async (engine, viewer) =>
            played = await new EvalPlayer(engine, eye, viewer, () => Task.CompletedTask).PlayAsync(conversation));
        return played.Single().Called;
    }

    /// <summary>The call as the model makes it, by the name the trial's file knows the tool by.</summary>
    private static EyeCall Written(TrialCall call)
    {
        var tool = Enum.GetValues<DeviceTool>().Single(one => new EyeCall(one).Written().Name == call.Tool);
        return new EyeCall(tool, JsonSerializer.Deserialize<Dictionary<string, object?>>(call.Input));
    }

    /// <summary>Whether the bench's agent asks a person before it makes this call.</summary>
    private static bool NeedsHisYes(EyeCall call) =>
        call.Tool is DeviceTool.CameraSetPan or DeviceTool.CameraSetTilt or DeviceTool.AudioSpeak;

    /// <summary>
    /// A reply as it is compared: whole, but for a picture's, which is read inside its frame, since the frame's
    /// boundary follows the time and the name that differ. Of a photo that was read only its frames' boundaries and its
    /// time are left out.
    /// </summary>
    private static string Comparable(string tool, string reply)
    {
        if (tool == ViewCall.Tool && reply.Contains("Taken at "))
            return Swap(Regex.Replace(reply, "boundary=\"[0-9a-f]+\"", "boundary"), "Taken at ", ", facing ", AnyTime);

        if (tool != EyeCall.Picture.Written().Name) return reply;

        Assert.That(OutsideText.TryReadInside(reply, out var inside), Is.True, $"It has no frame: {reply}");
        var named = Swap(inside ?? "", "its address left out: ", " (kind: ", AnyName);
        var sized = Swap(named, "size: ", " bytes", AnySize);
        return Swap(sized, "Taken at ", ", facing ", AnyTime);
    }

    /// <summary>
    /// The text with the one word between these two swapped for a fixed one. It fails when there isn't exactly one such
    /// place, or more than a word in it, so nothing else that differs can go unseen.
    /// </summary>
    private static string Swap(string text, string before, string after, string fixedWord)
    {
        var parts = text.Split(before);
        Assert.That(parts, Has.Length.EqualTo(2), $"\"{before}\" doesn't stand once in: {text}");

        var word = parts[^1].Split(after)[0];
        Assert.That(word, Is.Not.Empty.And.Not.Contain(" ").And.Length.LessThan(parts[^1].Length),
            $"No one word stands between \"{before}\" and \"{after}\" in: {text}");
        return $"{parts[0]}{before}{fixedWord}{parts[^1][word.Length..]}";
    }
}
