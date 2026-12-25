using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using LouisAgent.Core.Agent;
using LouisAgent.Core.Usage.Records;
using LouisAgent.SessionStream.Wire.Replies.Approvals;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Messages;
using Nagwag.Bench.Testing.Messages.Holes.Plays;
using Nagwag.Bench.Testing.Photos;
using Nagwag.Bench.Testing.Pictures;

namespace Nagwag.Bench.Testing.Evals;

/// <summary>
/// Plays the person in a conversation with the bench's agent, on whichever model its engine has. He says yes only to
/// the very call the conversation expects next, so a wrong angle never moves even the pretend head.
/// </summary>
/// <param name="engine">The agent he talks to.</param>
/// <param name="eye">The Eye he watches.</param>
/// <param name="viewer">What the agent's photos open in, on his screen.</param>
/// <param name="beforeYes">
/// Asked right before each yes, and it throws when that yes mustn't be given, such as when another Eye answers by then.
/// </param>
public sealed class EvalPlayer(AgentEngine engine, PretendEye eye, PretendViewer viewer, Func<Task> beforeYes)
{
    /// <summary>How many calls he answers in one turn before he gives up on a model that keeps asking.</summary>
    private const int MostAnswers = 10;

    /// <summary>
    /// Faces the Eye's camera where the conversation starts, puts its picture before it if it has one, plays every turn
    /// in one new chat, and gives back what happened in each. When the Eye stands in another scene than the
    /// conversation's, or the model or the chat fails, that goes to the caller and there is no play, since it says
    /// nothing about how well the model does the job.
    /// </summary>
    public async Task<IReadOnlyList<PlayedTurn>> PlayAsync(EvalConversation conversation,
        CancellationToken cancellationToken = default)
    {
        if (conversation.Turns.Count == 0)
        {
            var noTurns = new NoTurnsHoles(conversation.Id);
            throw new ArgumentException(MessageText.Format(EvalText.NoTurns, noTurns), nameof(conversation));
        }

        if (eye.Scene != conversation.Scene)
        {
            var another = new AnotherSceneHoles(conversation.Id, conversation.Scene.Wire(),
                eye.Scene?.Wire() ?? MessageText.Format(EvalText.NoScene));
            throw new ArgumentException(MessageText.Format(EvalText.AnotherScene, another), nameof(conversation));
        }

        await eye.Camera.FaceAsync(conversation.Facing);
        if (conversation.Picture is { } picture) eye.Camera.Show(EvalPictures.Read(picture));

        var chat = engine.StartConversation();
        // Whoever measures a run names each play for its costs. Without a name it gets one of its own.
        var session = UsageScope.Current?.Session ?? Guid.NewGuid().ToString("N");
        List<PlayedTurn> played = [];
        foreach (var (at, turn) in conversation.Turns.Index())
        {
            // Each message has its number, as in the terminal's chat, since some of what is allowed goes by it.
            using var message = UsageScope.Begin(session: session, turn: at + 1);
            played.Add(await PlayTurnAsync(chat, turn, cancellationToken));
        }

        return played;
    }

    /// <summary>
    /// Types this turn's words and answers each call that waits, until none does. A model that never stops asking is
    /// cut off, and the turn says so.
    /// </summary>
    private async Task<PlayedTurn> PlayTurnAsync(Conversation chat, EvalTurn turn, CancellationToken cancellationToken)
    {
        if (turn.FacesFirst is { } aim) await eye.Camera.FaceAsync(aim);

        // Only what comes after these is this turn's own.
        var (ordersBefore, picturesBefore, photosBefore, spokenBefore) =
            (eye.Camera.Orders.Count, eye.Camera.Taken.Count, viewer.Given.Count, eye.Speaker.Said.Count);
        var expected = new Queue<ExpectedCall>(turn.Calls);
        List<AnsweredCall> asked = [];
        List<MadeCall> called = [];
        List<string> said = [""];

        var (waiting, end) =
            await ReadAsync(engine.StreamPromptAsync(chat, turn.Says, cancellationToken), called, said);
        while (waiting.Count > 0 && asked.Count + waiting.Count <= MostAnswers)
        {
            foreach (var call in waiting)
            {
                // Read before the answer is given, so an order the head already has came without it.
                var answered = new AnsweredCall(call.Call, AnswerTo(call, expected),
                    [.. eye.Camera.Orders.Skip(ordersBefore)], eye.Camera.Taken.Count - picturesBefore);
                asked.Add(answered);
                if (answered.Answer != ApprovalChoice.Rejected) await beforeYes();
                Answer(chat, call, answered.Answer);
            }

            (waiting, end) = await ReadAsync(engine.StreamAnswersAsync(chat, cancellationToken), called, said);
        }

        List<string> spoken = [.. eye.Speaker.Said.Skip(spokenBefore).Select(utterance => utterance.Text)];
        return new PlayedTurn(asked, [.. eye.Camera.Orders.Skip(ordersBefore)],
            eye.Camera.Taken.Count - picturesBefore, viewer.Given.Count - photosBefore, called, spoken, said,
            TellBadEnd(waiting.Count > 0, asked.Count, end));
    }

    /// <summary>
    /// Why this is no proper end to a turn, or none when it is one. It is something the model did, so it is kept and
    /// marked like the rest of the turn.
    /// </summary>
    private static string? TellBadEnd(bool stillAsks, int answered, ChatFinishReason? end)
    {
        if (stillAsks)
        {
            var calls = new StillAskedHoles(answered);
            return MessageText.Format(EvalText.StillAsked, calls);
        }

        if (end == ChatFinishReason.Length) return MessageText.Format(EvalText.CutOff);
        return end == ChatFinishReason.ContentFilter ? MessageText.Format(EvalText.HeldBack) : null;
    }

    /// <summary>The answer the conversation has for the call it expects next, and a no to any other call.</summary>
    private static ApprovalChoice AnswerTo(AskedCall call, Queue<ExpectedCall> expected)
    {
        if (!expected.TryPeek(out var next) || !next.Matches(call.Call)) return ApprovalChoice.Rejected;

        return expected.Dequeue().Answer;
    }

    /// <summary>Gives the answer, and fails when the chat doesn't take it.</summary>
    private void Answer(Conversation chat, AskedCall call, ApprovalChoice choice)
    {
        var receipt = engine.AnswerApproval(chat, call.RequestId, choice);
        if (receipt.Status == ApprovalAnswerStatus.Recorded) return;

        var notTaken = new AnswerNotTakenHoles(call.Call, receipt.Status);
        throw new InvalidOperationException(MessageText.Format(EvalText.AnswerNotTaken, notTaken));
    }

    /// <summary>
    /// Follows the turn until it stops, adding each tool it calls and what the model writes to its last piece, and
    /// gives back the calls that now wait and why its last reply ended.
    /// </summary>
    private static async Task<(IReadOnlyList<AskedCall> Waiting, ChatFinishReason? End)> ReadAsync(
        IAsyncEnumerable<ChatResponseUpdate> turn, List<MadeCall> called, List<string> said)
    {
        List<AskedCall> waiting = [];
        ChatFinishReason? end = null;
        await foreach (var update in turn)
        {
            end = update.FinishReason ?? end;
            foreach (var content in update.Contents)
            {
                if (content is ToolApprovalRequestContent request) waiting.Add(AskedCall.Of(request));
                Follow(content, called);

                if (content is TextContent text) said[^1] += text.Text;
                // Whatever it writes after a call is a new piece.
                else if (content is FunctionCallContent or ToolApprovalRequestContent && said[^1].Length > 0)
                    said.Add("");
            }
        }

        return (waiting, end);
    }

    /// <summary>Keeps the call this is, or the answer that came back to one.</summary>
    private static void Follow(AIContent content, List<MadeCall> called)
    {
        if (content is FunctionResultContent result)
        {
            var at = called.FindIndex(call => call.Id == result.CallId);
            if (at < 0) return;

            called[at] = called[at] with
            {
                Result = result.Result?.ToString() ?? "",
                // A tool that failed threw. What it threw is never kept, only that it did and the words the model got.
                Failed = result.Exception is not null
            };
            return;
        }

        // A call he is asked about comes as a question, and again once he said yes. Its id says it is the same one.
        var made = content is ToolApprovalRequestContent asked ? asked.ToolCall : content;
        if (made is FunctionCallContent call && called.TrueForAll(known => known.Id != call.CallId))
            called.Add(new MadeCall(call.CallId, call.Name, AskedCall.InputOf(call), null, false));
    }
}
