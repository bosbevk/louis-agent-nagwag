using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Diagnostics;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes.Lights;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Control.Lights;

/// <summary>
/// The camera's own lights: off as it watches, and on as it verifies only when the lights were off, the scene is dark
/// and no caller has switched them in that Verification. Each Verification that changes nothing says why, once.
/// </summary>
/// <remarks>
/// An entry action run as a task of its own, chained after the one before: the controller starts and watches it but
/// never waits for it, so a slow switch or a camera that hangs never holds back a change of state, and Watching's off
/// still comes after the Verification before it, never beside it.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class ControllerLights(
    LightsTurn turn,
    SceneReads scenes,
    HealthRegister register,
    ILogger<ControllerLights> logger)
{
    /// <summary>The last lights' task started, which the next one follows.</summary>
    private Task _chain = Task.CompletedTask;

    /// <summary>
    /// Starts the lights' work of entering this state, after the work before it, and hands it back to watch; a state
    /// with no lights' work starts none. The task always ends well.
    /// </summary>
    public Task Enter(OperatingState state, StateTicket ticket, CancellationToken stoppingToken)
    {
        if (state is not (OperatingState.Watching or OperatingState.Verification))
            return Task.CompletedTask;

        // Only the controller's one reader enters a state, so the chain is never started from two places at once.
        var before = _chain;
        _chain = state == OperatingState.Watching
            ? AfterAsync(before, () => DarkenAsync(ticket, stoppingToken))
            : AfterAsync(before, () => DecideAsync(ticket, stoppingToken));
        return _chain;
    }

    /// <summary>Runs this lights' work once the one before has ended.</summary>
    private static async Task AfterAsync(Task before, Func<Task> next)
    {
        await before;
        await next();
    }

    /// <summary>
    /// Switches the lights off for Watching, on the program's stop alone, so a quick move out of Watching can't cut
    /// it off and a caller's switch never holds it back.
    /// </summary>
    private async Task DarkenAsync(StateTicket ticket, CancellationToken stoppingToken)
    {
        try
        {
            await turn.SwitchAsync(LightsRequester.Controller, LightsOutput.Off, ticket, stoppingToken);
        }
        catch (Exception failure)
        {
            Report(failure, OperatingState.Watching, stoppingToken);
        }
    }

    /// <summary>Decides on the lights for Verification while it lasts, and says once why nothing changed.</summary>
    private async Task DecideAsync(StateTicket ticket, CancellationToken stoppingToken)
    {
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(ticket.Lease, stoppingToken);
        try
        {
            await DecideWhileCurrentAsync(ticket, ending.Token, stoppingToken);
        }
        // The state's end is said once, a turn's refusal for a state already changed too; the program's stop says
        // nothing.
        catch (OperationCanceledException ended) when (ending.IsCancellationRequested || ticket.IsEndedBy(ended))
        {
            if (!stoppingToken.IsCancellationRequested)
                Say(ControllerMessage.VerificationEndedBeforeScene);
        }
        catch (Exception failure)
        {
            Report(failure, OperatingState.Verification, stoppingToken);
        }
    }

    /// <summary>
    /// Asks the register what the gate asks for a caller's on, then reads the output back, then the scene once, and
    /// switches on only on dark.
    /// </summary>
    private async Task DecideWhileCurrentAsync(StateTicket ticket, CancellationToken token, CancellationToken stopping)
    {
        // Lights not ok are left alone, with neither the turn nor the camera taken for them.
        var failing = ActionNeeds.For(DeviceAction.InfraredLightsOn)
            .Select(register.Check).SelectMany(check => check.Failing).ToList();
        if (failing.Count > 0)
        {
            var notOk = new LightsNotOkHoles(ToolGate.PartsInWords(failing));
            logger.LogInformation("{NotOk}", MessageText.Format(ControllerMessage.LightsNotOk, notOk));
            return;
        }

        // A read-back that fails is already marked down and warned of by its call.
        LightsOutput? output;
        try
        {
            output = await turn.TryReadOutputAsync(ticket, token);
        }
        catch (PartFailedException)
        {
            Say(ControllerMessage.LightsOutputUnreadable);
            return;
        }

        if (output is null)
        {
            Say(ControllerMessage.CallerSwitchedLights);
            return;
        }

        // Lit by its own infrared, a frame can't judge the scene, so none is read.
        if (output == LightsOutput.On)
        {
            Say(ControllerMessage.LightsAlreadyLit);
            return;
        }

        switch (await ReadSceneAsync(ticket, token, stopping))
        {
            case SceneLight.Dark:
                await SwitchOnAsync(ticket, token);
                break;
            case SceneLight.Light:
                Say(ControllerMessage.SceneLightEnough);
                break;
            case SceneLight.Unknown:
                Say(ControllerMessage.SceneUnknown);
                break;
        }
    }

    /// <summary>
    /// Waits for the scene's light while Verification lasts, or nothing when the read failed, which reports itself, or
    /// when Verification ended with the camera module down, whose fault speaks for itself.
    /// </summary>
    private async Task<SceneLight?> ReadSceneAsync(
        StateTicket ticket, CancellationToken token, CancellationToken stopping)
    {
        // Verification's end cuts the wait short and asks the camera's call to stop, but the camera stays held until
        // that call returns or misses the capture's deadline, past which the overdue call keeps the module from every
        // other call. A take refused for a state already changed goes up as that end too, so it is said once.
        try
        {
            return await scenes.ReadAsync(ticket, token, stopping);
        }
        catch (Exception failure) when (!token.IsCancellationRequested && !ticket.IsEndedBy(failure))
        {
            return null;
        }
        // Past the filter above, Verification has ended; with the module down, its own fault ended it, which its
        // mark-down has said. The register is written before the state can change, so whichever of the two came
        // first, the answer is the same. The program's stop goes up as it always has.
        catch (Exception) when (!stopping.IsCancellationRequested && !register.Check(SceneReads.Needs).IsMet)
        {
            return null;
        }
    }

    /// <summary>
    /// Switches the lights on unless a caller switched them in this Verification; the driver's refusal is said once,
    /// its call having marked the lights down.
    /// </summary>
    private async Task SwitchOnAsync(StateTicket ticket, CancellationToken token)
    {
        try
        {
            if (!await turn.TryTurnOnAsync(ticket, token))
                Say(ControllerMessage.CallerSwitchedLights);
        }
        catch (PartFailedException refused)
        {
            var why = new LightsOnRefusedHoles(refused.Reason.Wire());
            logger.LogInformation("{Refused}", MessageText.Format(ControllerMessage.LightsOnRefused, why));
        }
    }

    /// <summary>Says once why a Verification left the lights as they were.</summary>
    private void Say(ControllerMessage why) => logger.LogInformation("{Why}", MessageText.Template(why));

    /// <summary>
    /// Warns of lights' work that failed with no part at fault: a part's fault was marked down by its call, and the
    /// program's stop is no failure.
    /// </summary>
    private void Report(Exception failure, OperatingState state, CancellationToken stoppingToken)
    {
        var stopped = failure is OperationCanceledException && stoppingToken.IsCancellationRequested;
        if (failure is PartFailedException || stopped)
            return;

        var failed = new LightsWorkFailedHoles(state, DiagnosticText.From(failure));
        logger.LogWarning("{Failed}", MessageText.Format(ControllerMessage.LightsWorkFailed, failed));
    }
}
