using LouisAgent.Core.Agent;
using LouisAgent.SessionStream.Wire.Replies.Approvals;
using LouisAgent.SessionStream.Wire.Requests.Approvals;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;

namespace Nagwag.Bench.Testing.Evals;

/// <summary>
/// Plays the person in a conversation with the bench's agent, on whichever model its engine has. He says yes only to
/// the very call the conversation expects next, so a wrong angle never moves even the pretend head.
/// </summary>
public sealed class EvalPlayer(AgentEngine engine, PretendEye eye)
{
    /// <summary>How many calls he answers in one turn before he gives up on a model that keeps asking.</summary>
    private const int MostAnswers = 10;

    /// <summary>
    /// Has the Eye notice someone, faces its camera where the conversation starts, and plays every turn in one new
    /// chat. Gives back what happened in each.
    /// </summary>
    public async Task<IReadOnlyList<PlayedTurn>> PlayAsync(EvalConversation conversation)
    {
        if (conversation.Turns.Count == 0)
            throw new ArgumentException($"\"{conversation.Name}\" has no turns, so it would prove nothing.",
                nameof(conversation));

        await eye.NoticeSomeoneAsync();
        await eye.Camera.FaceAsync(conversation.Facing);

        var chat = engine.StartConversation();
        List<PlayedTurn> played = [];
        foreach (var turn in conversation.Turns)
            played.Add(await PlayTurnAsync(chat, turn));
        return played;
    }

    /// <summary>
    /// Types this turn's words and answers each call that waits, until none does. A turn that breaks off is kept too,
    /// with why.
    /// </summary>
    private async Task<PlayedTurn> PlayTurnAsync(Conversation chat, EvalTurn turn)
    {
        // Only what comes after these is this turn's own.
        var (ordersBefore, picturesBefore) = (eye.Camera.Orders.Count, eye.Camera.Taken.Count);
        var expected = new Queue<ExpectedCall>(turn.Calls);
        List<AnsweredCall> asked = [];
        List<string> said = [""];
        string? error = null;

        try
        {
            var waiting = await ReadAsync(engine.StreamPromptAsync(chat, turn.Says), said);
            while (waiting.Count > 0)
            {
                foreach (var call in waiting)
                {
                    if (asked.Count == MostAnswers)
                        throw new InvalidOperationException($"It still asked after {MostAnswers} calls were answered.");

                    // Read before the answer is given, so an order the head already has came without it.
                    var answered = new AnsweredCall(call.Call, AnswerTo(call, expected),
                        [.. eye.Camera.Orders.Skip(ordersBefore)], eye.Camera.Taken.Count - picturesBefore);
                    asked.Add(answered);
                    Answer(chat, call, answered.Answer);
                }

                waiting = await ReadAsync(engine.StreamAnswersAsync(chat), said);
            }
        }
        catch (Exception broken)
        {
            // Whatever broke the turn is a finding about it, not a reason to lose what was seen before.
            error = $"{broken.GetType().Name}: {broken.Message}";
        }

        return new PlayedTurn(asked, [.. eye.Camera.Orders.Skip(ordersBefore)],
            eye.Camera.Taken.Count - picturesBefore, said, error);
    }

    /// <summary>The answer the conversation has for the call it expects next, and a no to any other call.</summary>
    private static ApprovalChoice AnswerTo(AskedCall call, Queue<ExpectedCall> expected)
    {
        if (!expected.TryPeek(out var next) || next.Text != call.Call) return ApprovalChoice.Rejected;

        return expected.Dequeue().Answer;
    }

    /// <summary>Gives the answer, and breaks the turn off when the chat doesn't take it.</summary>
    private void Answer(Conversation chat, AskedCall call, ApprovalChoice choice)
    {
        var receipt = engine.AnswerApproval(chat, call.RequestId, choice);
        if (receipt.Status != ApprovalAnswerStatus.Recorded)
            throw new InvalidOperationException($"The answer to {call.Call} wasn't taken: {receipt.Status}.");
    }

    /// <summary>
    /// Follows the turn until it stops, adding what the model writes to its last piece, and gives back the calls that
    /// now wait.
    /// </summary>
    private static async Task<IReadOnlyList<AskedCall>> ReadAsync(IAsyncEnumerable<ChatResponseUpdate> turn,
        List<string> said)
    {
        List<AskedCall> waiting = [];
        await foreach (var update in turn)
            foreach (var content in update.Contents)
            {
                if (content is ToolApprovalRequestContent request) waiting.Add(AskedCall.Of(request));

                if (content is TextContent text) said[^1] += text.Text;
                // Whatever it writes after a call is a new piece.
                else if (content is FunctionCallContent or ToolApprovalRequestContent && said[^1].Length > 0)
                    said.Add("");
            }

        return waiting;
    }
}
