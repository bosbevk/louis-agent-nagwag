using Nagwag.Bench.Checks.Typed.Screen;
using Nagwag.Bench.Testing.Chat;
using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Bench.Checks.Typed.Steps;

/// <summary>
/// The answers typed while one line was played. They show afterwards whether each reached the question it was typed at.
/// </summary>
/// <param name="step">The line, with the answers it has.</param>
public sealed class GivenAnswers(TypedStep step)
{
    private readonly List<string> _asked = [];
    private readonly List<EyeCall> _yeses = [];

    /// <summary>What to type at this question: the line's own answer to it, and a no to any other.</summary>
    public string AnswerTo(string call)
    {
        var answer = step.FindAnswer(call, _asked);
        _asked.Add(call);
        if (answer is null) return TypedAnswer.No;

        if (answer.IsYes) _yeses.Add(answer.Call);
        return answer.Typed;
    }

    /// <summary>
    /// Whether the answers match what the command line did. When they don't, words that only looked like a question got
    /// one, and it went to whatever was asked next.
    /// </summary>
    /// <param name="turn">What the screen showed.</param>
    /// <param name="facing">Where the camera faced before the line.</param>
    /// <param name="orders">What the head got.</param>
    public bool Match(ScreenTurn turn, AimAngles facing, IReadOnlyList<AimAngles> orders) =>
        HaveTheirCalls(turn) && HaveAYesForEach(orders, facing);

    /// <summary>
    /// Whether each question was a real one. After its answer, a yes or a no, the program always writes the call.
    /// </summary>
    private bool HaveTheirCalls(ScreenTurn turn)
    {
        var calls = turn.Calls.ToList();
        return _asked.All(calls.Remove);
    }

    /// <summary>
    /// Whether every order is what one of the yeses was for. A yes with no order is fine, since the Eye may refuse it.
    /// </summary>
    private bool HaveAYesForEach(IReadOnlyList<AimAngles> orders, AimAngles facing)
    {
        var yeses = _yeses.ToList();
        foreach (var order in orders)
        {
            var its = yeses.FindIndex(yes => yes.TurnFrom(facing) == order);
            if (its < 0) return false;

            yeses.RemoveAt(its);
            facing = order;
        }

        return true;
    }
}
