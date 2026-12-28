using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Time.Testing;
using ModelContextProtocol.Server;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Pace;
using Nagwag.Devices.Service.Tests.Frames.Strip;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Tests.Camera.Feed;

/// <summary>
/// The busy answer itself: its words, and that a call which ended while the camera was still busy, or still held back,
/// is answered as that, never as a camera to ask again.
/// </summary>
public class BusyAnswerTests
{
    /// <summary>How long real time is given for something the test has already decided to happen.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static readonly CameraOptions Settings = new();

    /// <summary>The words a busy camera's caller hears.</summary>
    [Test]
    public void TheBusyWords_SayNoPictureWasTaken_AndWhenToStopAsking()
    {
        var words = MessageText.Template(CameraToolMessage.ModuleBusy);

        Assert.That(words.ReplaceLineEndings("\n"), Is.EqualTo(
            "The camera is busy with another picture, or is just starting or closing. No picture was taken.\n" +
            "Ask once more in a few seconds; if it is still busy, stop asking and say so."));
    }

    /// <summary>
    /// A caller who cancelled hears of the cancellation, though the camera then says it is busy or that this was too
    /// soon.
    /// </summary>
    [Test]
    public async Task ACancelledCallOfABusyCamera_IsTheCancellation([Values] bool saysTooSoon)
    {
        var ended = await EndOfAHeldPictureAsync(saysTooSoon, (cancel, _) => cancel.CancelAsync());

        Assert.That(ended, Is.InstanceOf<OperationCanceledException>());
    }

    /// <summary>
    /// A state that ended meanwhile is answered as that, though the camera then says it is busy or that this was too
    /// soon.
    /// </summary>
    [Test]
    public async Task ABusyCameraWhoseStateEnded_IsTheEndOfTheState([Values] bool saysTooSoon)
    {
        var ended = await EndOfAHeldPictureAsync(saysTooSoon, (cancel, states) =>
        {
            states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out var _);
            return Task.CompletedTask;
        });

        Assert.That(ended, Is.InstanceOf<OperationCanceledException>());
    }

    /// <summary>
    /// Asks for a picture of a camera that holds it until it is called off, ends it this way, and gives what the tool
    /// then answered or threw, which the gate in front of it would settle.
    /// </summary>
    private static async Task<object> EndOfAHeldPictureAsync(bool saysTooSoon,
        Func<CancellationTokenSource, CameraStates, Task> endAsync)
    {
        var camera = new BusyOnCallOffCamera(saysTooSoon);
        var clock = new FakeTimeProvider();
        using var store = new FrameStore(FrameLimits.Default, clock);
        using var states = new CameraStates(clock);
        var tools = new CameraTools(camera, store, new FrameAddress("gate-camera"), new CameraWork(states, clock),
            LonePartCalls.Create(), OpenPace.Create(), Settings.CaptureDeadline, turns: true, PictureRequest.Usual,
            FrameStripRig.CreateWordless());
        var ended = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var mcp = await InMemoryMcp.StartAsync(tools.ServerTools, [], filters: Watched(ended, states));
        using var cancel = new CancellationTokenSource();
        var call = mcp.Client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire(), cancellationToken: cancel.Token)
            .AsTask();
        await camera.Capturing.WaitAsync(Patience);

        await endAsync(cancel, states);
        var tool = await ended.Task.WaitAsync(Patience);
        await ((Task)call).WaitAsync(Patience).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return tool;
    }

    /// <summary>Every call let in under the state now, with what its tool answers or throws kept.</summary>
    private static Action<McpRequestFilters> Watched(TaskCompletionSource<object> ended, CameraStates states) =>
        filters =>
        {
            filters.CallToolFilters.Add(next => async (call, token) =>
            {
                try
                {
                    var answer = await next(call, token);
                    ended.TrySetResult(answer);
                    return answer;
                }
                catch (Exception failure)
                {
                    ended.TrySetResult(failure);
                    throw;
                }
            });
            Admitting.Now(states)(filters);
        };
}
