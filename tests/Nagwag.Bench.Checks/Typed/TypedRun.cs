using System.Diagnostics;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Typed.Stops;
using Nagwag.Bench.Checks.Pretend;
using Nagwag.Bench.Checks.Typed.Screen;
using Nagwag.Bench.Checks.Typed.Steps;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.Aim;
using NUnit.Framework;

namespace Nagwag.Bench.Checks.Typed;

/// <summary>
/// Types lines into the real command line, answers what it asks, and judges each line by what reached the head and by
/// what the screen showed.
/// </summary>
/// <param name="screen">Where the person who started it is told how it goes.</param>
/// <param name="perLine">How long one line may take, answers and all; two minutes when nobody says.</param>
/// <param name="kill">How the command line is ended when it doesn't leave by itself, unless it is killed.</param>
public sealed class TypedRun(TextWriter screen, TimeSpan? perLine = null, Action<Process>? kill = null)
{
    /// <summary>The program's own command that says what the chat used so far. No model is asked.</summary>
    private const string AskTheCost = "/usage";

    /// <summary>How long the program may take to open its chat, or to say what it cost.</summary>
    private static readonly TimeSpan ByItself = TimeSpan.FromSeconds(90);

    private readonly TimeSpan _perLine = perLine ?? TimeSpan.FromMinutes(2);

    /// <summary>Starts a pretend Eye for these lines, and types them.</summary>
    public async Task<EvalVerdict> RunAsync(IReadOnlyList<TypedStep> steps, CancellationToken stopping = default)
    {
        PretendEye eye;
        try
        {
            eye = await PretendEye.StartAsync();
        }
        // The Eye takes no notice of a stop, so its start goes on to its end. One that fails says why, unless a person
        // has asked for a stop meanwhile.
        catch (Exception broken) when (stopping.IsCancellationRequested || broken is AssertionException)
        {
            return new TypedReport(screen, steps.Count).TellEnd(Explain(broken, stopping));
        }

        await using (eye)
            return await RunAsync(eye, steps, stopping);
    }

    /// <summary>
    /// Types these lines into one chat with this Eye. Nothing is started, and nothing typed, while the Eye isn't all
    /// pretend. The program that was started is ended before this returns, however it went, and named if it lives on.
    /// </summary>
    public async Task<EvalVerdict> RunAsync(PretendEye eye, IReadOnlyList<TypedStep> steps,
        CancellationToken stopping = default)
    {
        var report = new TypedReport(screen, steps.Count);
        try
        {
            // Before there is a program at all, so nothing real can be ordered by one.
            await PretendCheck.RequireAsync(eye.Address);
            stopping.ThrowIfCancellationRequested();
            await eye.NoticeSomeoneAsync();
            await eye.Camera.FaceAsync(TypedSteps.Facing);

            await using var program = TypedProgram.Start(eye.Address, kill ?? (started => started.Kill()),
                report.TellStillRuns);
            await OpenAsync(program, stopping);
            // Another Eye can take the address while the program starts. From here on the program itself ends the chat
            // when the Eye it opened with is no longer the one that answers.
            await PretendCheck.RequireAsync(eye.Address);
            report.TellStart(_perLine);
            var broke = await TypeEachAsync(program, eye, steps, report, stopping);

            await TellCostAsync(program, report, broke, stopping);
            await program.LeaveAsync();
            return report.TellEnd(broke);
        }
        catch (Exception broken) when (stopping.IsCancellationRequested ||
                                       broken is ChatBrokenException or NotPretendException or AssertionException)
        {
            return report.TellEnd(Explain(broken, stopping));
        }
    }

    /// <summary>
    /// Why the run stopped. Once a person has asked for that, it is why, whatever broke because of it. Any other
    /// failure that gets here is written for a person already.
    /// </summary>
    private static string Explain(Exception broken, CancellationToken stopping) => stopping.IsCancellationRequested
        ? MessageText.Format(ChecksUserText.StoppedByHand)
        : broken.Message;

    /// <summary>Waits until the program asks for its first line, and says why when it never does.</summary>
    private static async Task OpenAsync(TypedProgram program, CancellationToken stopping)
    {
        var opening = await ReadAsync(program, NoToAll(program), ByItself, stopping);
        if (!opening.HasEnded) return;

        // No model was asked yet, so nothing it wrote can hold the words of one.
        await program.EndAsync();
        var written = new NeverOpenedHoles(string.Join(Environment.NewLine, program.Notes));
        throw new ChatBrokenException(MessageText.Format(TypedUserText.NeverOpened, written));
    }

    /// <summary>
    /// Types and judges each line. It stops after a turn that broke off, and says so: nothing after it would go better.
    /// Once an answer went astray it throws, since whatever is typed next could go astray as well.
    /// </summary>
    private async Task<string?> TypeEachAsync(TypedProgram program, PretendEye eye, IReadOnlyList<TypedStep> steps,
        TypedReport report, CancellationToken stopping)
    {
        foreach (var step in steps)
        {
            // Only what comes after these is this line's own.
            var (ordersBefore, notesBefore) = (eye.Camera.Orders.Count, program.Notes.Count);
            var facing = eye.Camera.Aim;
            var given = new GivenAnswers(step);
            await program.TypeAsync(step.Line);
            var turn = await ReadOnAsync(program, call => program.TypeAsync(given.AnswerTo(call)), _perLine, stopping);
            if (turn.HasFailed) return MessageText.Format(TypedUserText.TurnFailed);

            List<AimAngles> orders = [.. eye.Camera.Orders.Skip(ordersBefore)];
            // Words can look like a question or the prompt to the letter, so only what came of it tells.
            if (!turn.IsReplyTo(step.Line) || !given.Match(turn, facing, orders)) throw OutOfStep(step.Line, turn);

            var wasNoted = step.Note is null || await program.HasNotedAsync(step.Note, notesBefore, stopping);
            report.TellLine(step.Line, turn, step.FindMisses(turn, orders, wasNoted));
        }

        return null;
    }

    /// <summary>
    /// Has the program say what the chat cost, and passes that on. What isn't its answer is never shown after a turn
    /// that broke off, since it could be the rest of that error.
    /// </summary>
    private static async Task TellCostAsync(TypedProgram program, TypedReport report, string? broke,
        CancellationToken stopping)
    {
        await program.TypeAsync(AskTheCost);
        var turn = await ReadOnAsync(program, NoToAll(program), ByItself, stopping);
        if (turn.HasFailed) throw new ChatBrokenException(MessageText.Format(TypedUserText.TurnFailed));

        var isTheCost = turn.IsReplyTo(AskTheCost);
        if (isTheCost) report.TellCost(turn);
        if (!isTheCost && broke is null) throw OutOfStep(AskTheCost, turn);
    }

    /// <summary>What stops the run once an answer or a line went to something else than it was typed at.</summary>
    private static ChatBrokenException OutOfStep(string line, ScreenTurn turn)
    {
        var apart = new OutOfStepHoles(line, turn.Text.Trim());
        return new ChatBrokenException(MessageText.Format(TypedUserText.OutOfStep, apart));
    }

    /// <summary>Types a no to every call, for where none should come.</summary>
    private static Func<string, Task> NoToAll(TypedProgram program) => _ => program.TypeAsync(TypedAnswer.No);

    /// <summary>Reads a turn of a chat that should go on after it.</summary>
    private static async Task<ScreenTurn> ReadOnAsync(TypedProgram program, Func<string, Task> answer,
        TimeSpan patience, CancellationToken stopping)
    {
        var turn = await ReadAsync(program, answer, patience, stopping);
        return turn.HasEnded ? throw new ChatBrokenException(MessageText.Format(TypedUserText.ChatEnded)) : turn;
    }

    /// <summary>Reads until the program waits for a line or ends, and gives up when it does neither in time.</summary>
    private static async Task<ScreenTurn> ReadAsync(TypedProgram program, Func<string, Task> answer, TimeSpan patience,
        CancellationToken stopping)
    {
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(stopping);
        ending.CancelAfter(patience);
        try
        {
            return await program.Screen.ReadTurnAsync(answer, ending.Token);
        }
        catch (OperationCanceledException) when (!stopping.IsCancellationRequested)
        {
            var slow = new TooSlowHoles(patience.TotalSeconds);
            throw new ChatBrokenException(MessageText.Format(TypedUserText.TooSlow, slow));
        }
    }
}
